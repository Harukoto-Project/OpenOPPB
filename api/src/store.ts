import { aggregatePreset } from './median';
import { evaluateRateLimit, windowId } from './rateLimit';
import type {
  AvatarPreset,
  PresetSummary,
  RateLimitConfig,
  ReportPayload,
} from './types';

export const MIN_DISTINCT_SENDERS = 3;
export const MAX_REPORTS_PER_AVATAR = 64;
export const MAX_AVATARS_PER_SENDER = 32;
export const UNPUBLISHED_TTL_MS = 30 * 24 * 60 * 60 * 1000;

export type InsertReportResult =
  | {
      ok: true;
      published: boolean;
      preset: AvatarPreset | null;
      reportCount: number;
    }
  | {
      ok: false;
      status: 409;
      error: string;
    };

export type PresetPage = {
  presets: PresetSummary[];
  nextCursor: string | null;
};

export type Store = {
  insertReport(
    report: ReportPayload,
    senderHash: string,
    nowMs: number,
  ): Promise<InsertReportResult>;
  listPresets(limit: number, cursor: string | null): Promise<PresetPage>;
  getPreset(avatarId: string): Promise<AvatarPreset | null>;
  consumeRateLimit(
    ipHash: string,
    config: RateLimitConfig,
    nowMs: number,
  ): Promise<{ allowed: boolean; remaining: number; retryAfterSec: number }>;
};

type StoredReport = {
  report: ReportPayload;
  senderHash: string;
  createdAt: number;
};

type StoredPreset = {
  preset: AvatarPreset;
  updatedAt: number;
  revision: number;
  published: boolean;
};

export function parseCursor(
  cursor: string | null,
): { updatedAt: number; avatarId: string } | null {
  if (!cursor) {
    return null;
  }
  const split = cursor.indexOf(':');
  if (split <= 0) {
    return null;
  }
  const updatedAt = Number(cursor.slice(0, split));
  const avatarId = cursor.slice(split + 1);
  if (!Number.isFinite(updatedAt) || avatarId.length === 0) {
    return null;
  }
  return { updatedAt, avatarId };
}

export function encodeCursor(updatedAt: number, avatarId: string): string {
  return `${updatedAt}:${avatarId}`;
}

function pageFrom(rows: Array<PresetSummary>, limit: number): PresetPage {
  const sliced = rows.slice(0, limit);
  const last = sliced[sliced.length - 1];
  return {
    presets: sliced,
    nextCursor:
      rows.length > limit && last
        ? encodeCursor(last.updatedAt, last.avatarId)
        : null,
  };
}

export class MemoryStore implements Store {
  private readonly reports = new Map<string, StoredReport[]>();
  private readonly presets = new Map<string, StoredPreset>();
  private readonly limits = new Map<string, number>();

  async insertReport(
    report: ReportPayload,
    senderHash: string,
    nowMs: number,
  ): Promise<InsertReportResult> {
    const list = this.reports.get(report.avatarId) ?? [];
    const existingIndex = list.findIndex(
      (entry) => entry.senderHash === senderHash,
    );
    if (existingIndex < 0 && list.length >= MAX_REPORTS_PER_AVATAR) {
      return { ok: false, status: 409, error: 'report limit exceeded' };
    }
    if (
      existingIndex < 0 &&
      this.avatarCountForSender(senderHash) >= MAX_AVATARS_PER_SENDER
    ) {
      return { ok: false, status: 409, error: 'avatar limit exceeded' };
    }
    const next: StoredReport = { report, senderHash, createdAt: nowMs };
    if (existingIndex >= 0) {
      list[existingIndex] = next;
    } else {
      list.push(next);
    }
    this.reports.set(report.avatarId, list);
    const preset = aggregatePreset(
      report.avatarId,
      list.map((entry) => entry.report),
    );
    if (!preset) {
      throw new Error('preset aggregation failed');
    }
    const published = list.length >= MIN_DISTINCT_SENDERS;
    const previous = this.presets.get(report.avatarId);
    this.presets.set(report.avatarId, {
      preset,
      updatedAt: nowMs,
      revision: (previous?.revision ?? 0) + 1,
      published,
    });
    return {
      ok: true,
      published,
      preset: published ? preset : null,
      reportCount: list.length,
    };
  }

  async listPresets(limit: number, cursor: string | null): Promise<PresetPage> {
    const parsed = parseCursor(cursor);
    const rows = [...this.presets.entries()]
      .filter(([, entry]) => entry.published)
      .map(([avatarId, entry]) => ({
        avatarId,
        avatarName: entry.preset.avatarName,
        reportCount: entry.preset.reportCount,
        updatedAt: entry.updatedAt,
      }))
      .sort((a, b) => {
        if (b.updatedAt !== a.updatedAt) {
          return b.updatedAt - a.updatedAt;
        }
        return b.avatarId.localeCompare(a.avatarId);
      })
      .filter((row) => {
        if (!parsed) {
          return true;
        }
        if (row.updatedAt < parsed.updatedAt) {
          return true;
        }
        return (
          row.updatedAt === parsed.updatedAt && row.avatarId < parsed.avatarId
        );
      });
    return pageFrom(rows, limit);
  }

  async getPreset(avatarId: string): Promise<AvatarPreset | null> {
    const entry = this.presets.get(avatarId);
    if (!entry?.published) {
      return null;
    }
    return entry.preset;
  }

  async consumeRateLimit(
    ipHash: string,
    config: RateLimitConfig,
    nowMs: number,
  ): Promise<{ allowed: boolean; remaining: number; retryAfterSec: number }> {
    const key = `${ipHash}:${windowId(nowMs, config.windowSec)}`;
    const current = this.limits.get(key) ?? 0;
    if (current >= config.max) {
      return evaluateRateLimit(current + 1, config, nowMs);
    }
    const next = current + 1;
    this.limits.set(key, next);
    return evaluateRateLimit(next, config, nowMs);
  }

  private avatarCountForSender(senderHash: string): number {
    let count = 0;
    for (const entries of this.reports.values()) {
      if (entries.some((entry) => entry.senderHash === senderHash)) {
        count += 1;
      }
    }
    return count;
  }
}

export class D1Store implements Store {
  constructor(private readonly db: D1Database) {}

  async insertReport(
    report: ReportPayload,
    senderHash: string,
    nowMs: number,
  ): Promise<InsertReportResult> {
    const existing = await this.db
      .prepare('SELECT id FROM reports WHERE avatar_id = ? AND sender_hash = ?')
      .bind(report.avatarId, senderHash)
      .first<{ id: string }>();
    if (!existing) {
      const avatarCount = await this.db
        .prepare(
          'SELECT COUNT(DISTINCT avatar_id) AS count FROM reports WHERE sender_hash = ?',
        )
        .bind(senderHash)
        .first<{ count: number }>();
      if ((avatarCount?.count ?? 0) >= MAX_AVATARS_PER_SENDER) {
        return { ok: false, status: 409, error: 'avatar limit exceeded' };
      }
    }

    const id = existing?.id ?? crypto.randomUUID();
    const inserted = existing
      ? await this.db
          .prepare(
            'UPDATE reports SET avatar_name = ?, identity_hash = ?, payload = ?, created_at = ? WHERE avatar_id = ? AND sender_hash = ?',
          )
          .bind(
            report.avatarName,
            report.identityHash,
            JSON.stringify(report),
            nowMs,
            report.avatarId,
            senderHash,
          )
          .run()
      : await this.db
          .prepare(
            'INSERT INTO reports (id, avatar_id, avatar_name, identity_hash, sender_hash, payload, created_at) SELECT ?, ?, ?, ?, ?, ?, ? WHERE (SELECT COUNT(*) FROM reports WHERE avatar_id = ?) < ?',
          )
          .bind(
            id,
            report.avatarId,
            report.avatarName,
            report.identityHash,
            senderHash,
            JSON.stringify(report),
            nowMs,
            report.avatarId,
            MAX_REPORTS_PER_AVATAR,
          )
          .run();
    if (!existing && (inserted.meta.changes ?? 0) === 0) {
      const raced = await this.db
        .prepare(
          'SELECT id FROM reports WHERE avatar_id = ? AND sender_hash = ?',
        )
        .bind(report.avatarId, senderHash)
        .first<{ id: string }>();
      if (!raced) {
        return { ok: false, status: 409, error: 'report limit exceeded' };
      }
      await this.db
        .prepare(
          'UPDATE reports SET avatar_name = ?, identity_hash = ?, payload = ?, created_at = ? WHERE avatar_id = ? AND sender_hash = ?',
        )
        .bind(
          report.avatarName,
          report.identityHash,
          JSON.stringify(report),
          nowMs,
          report.avatarId,
          senderHash,
        )
        .run();
    }

    for (let attempt = 0; attempt < 3; attempt += 1) {
      const current = await this.db
        .prepare('SELECT revision FROM presets WHERE avatar_id = ?')
        .bind(report.avatarId)
        .first<{ revision: number }>();
      const rows = await this.db
        .prepare(
          'SELECT payload FROM reports WHERE avatar_id = ? ORDER BY created_at ASC LIMIT ?',
        )
        .bind(report.avatarId, MAX_REPORTS_PER_AVATAR)
        .all<{ payload: string }>();
      const reports = (rows.results ?? []).map(
        (row) => JSON.parse(row.payload) as ReportPayload,
      );
      const preset = aggregatePreset(report.avatarId, reports);
      if (!preset) {
        throw new Error('preset aggregation failed');
      }
      const published = reports.length >= MIN_DISTINCT_SENDERS ? 1 : 0;
      if (!current) {
        try {
          await this.db
            .prepare(
              'INSERT INTO presets (avatar_id, avatar_name, payload, report_count, revision, published, updated_at) VALUES (?, ?, ?, ?, 1, ?, ?)',
            )
            .bind(
              preset.avatarId,
              preset.avatarName,
              JSON.stringify(preset),
              preset.reportCount,
              published,
              nowMs,
            )
            .run();
          return {
            ok: true,
            published: published === 1,
            preset: published === 1 ? preset : null,
            reportCount: reports.length,
          };
        } catch {
          continue;
        }
      }
      const updated = await this.db
        .prepare(
          'UPDATE presets SET avatar_name = ?, payload = ?, report_count = ?, revision = revision + 1, published = ?, updated_at = ? WHERE avatar_id = ? AND revision = ?',
        )
        .bind(
          preset.avatarName,
          JSON.stringify(preset),
          preset.reportCount,
          published,
          nowMs,
          report.avatarId,
          current.revision,
        )
        .run();
      if ((updated.meta.changes ?? 0) > 0) {
        return {
          ok: true,
          published: published === 1,
          preset: published === 1 ? preset : null,
          reportCount: reports.length,
        };
      }
    }

    throw new Error('preset update conflict');
  }

  async listPresets(limit: number, cursor: string | null): Promise<PresetPage> {
    const parsed = parseCursor(cursor);
    const query = parsed
      ? 'SELECT avatar_id, avatar_name, report_count, updated_at FROM presets WHERE published = 1 AND (updated_at < ? OR (updated_at = ? AND avatar_id < ?)) ORDER BY updated_at DESC, avatar_id DESC LIMIT ?'
      : 'SELECT avatar_id, avatar_name, report_count, updated_at FROM presets WHERE published = 1 ORDER BY updated_at DESC, avatar_id DESC LIMIT ?';
    const statement = this.db.prepare(query);
    const rows = parsed
      ? await statement
          .bind(parsed.updatedAt, parsed.updatedAt, parsed.avatarId, limit + 1)
          .all<{
            avatar_id: string;
            avatar_name: string;
            report_count: number;
            updated_at: number;
          }>()
      : await statement.bind(limit + 1).all<{
          avatar_id: string;
          avatar_name: string;
          report_count: number;
          updated_at: number;
        }>();
    const mapped = (rows.results ?? []).map((row) => ({
      avatarId: row.avatar_id,
      avatarName: row.avatar_name,
      reportCount: row.report_count,
      updatedAt: row.updated_at,
    }));
    return pageFrom(mapped, limit);
  }

  async getPreset(avatarId: string): Promise<AvatarPreset | null> {
    const row = await this.db
      .prepare(
        'SELECT payload FROM presets WHERE avatar_id = ? AND published = 1',
      )
      .bind(avatarId)
      .first<{ payload: string }>();
    if (!row) {
      return null;
    }
    return JSON.parse(row.payload) as AvatarPreset;
  }

  async consumeRateLimit(
    ipHash: string,
    config: RateLimitConfig,
    nowMs: number,
  ): Promise<{ allowed: boolean; remaining: number; retryAfterSec: number }> {
    const currentWindow = windowId(nowMs, config.windowSec);
    const existing = await this.db
      .prepare(
        'SELECT count FROM rate_limits WHERE ip_hash = ? AND window_id = ?',
      )
      .bind(ipHash, currentWindow)
      .first<{ count: number }>();
    if ((existing?.count ?? 0) >= config.max) {
      return evaluateRateLimit((existing?.count ?? 0) + 1, config, nowMs);
    }
    const row = await this.db
      .prepare(
        'INSERT INTO rate_limits (ip_hash, window_id, count) VALUES (?, ?, 1) ON CONFLICT(ip_hash, window_id) DO UPDATE SET count = count + 1 RETURNING count',
      )
      .bind(ipHash, currentWindow)
      .first<{ count: number }>();
    return evaluateRateLimit(row?.count ?? 1, config, nowMs);
  }

  async purgeUnpublished(beforeMs: number): Promise<void> {
    await this.db
      .prepare(
        'DELETE FROM reports WHERE avatar_id IN (SELECT avatar_id FROM presets WHERE published = 0 AND updated_at < ?)',
      )
      .bind(beforeMs)
      .run();
    await this.db
      .prepare('DELETE FROM presets WHERE published = 0 AND updated_at < ?')
      .bind(beforeMs)
      .run();
  }

  async purgeRateLimits(beforeWindowId: number): Promise<void> {
    await this.db
      .prepare('DELETE FROM rate_limits WHERE window_id < ?')
      .bind(beforeWindowId)
      .run();
  }
}
