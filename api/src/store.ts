import { aggregatePreset } from './median';
import type {
  AvatarPreset,
  PresetSummary,
  RateLimitConfig,
  ReportPayload,
} from './types';
import { evaluateRateLimit, windowId } from './rateLimit';

export type Store = {
  insertReport(report: ReportPayload, nowMs: number): Promise<AvatarPreset>;
  listPresets(): Promise<PresetSummary[]>;
  getPreset(avatarId: string): Promise<AvatarPreset | null>;
  consumeRateLimit(
    ipHash: string,
    config: RateLimitConfig,
    nowMs: number,
  ): Promise<{ allowed: boolean; remaining: number; retryAfterSec: number }>;
};

export class MemoryStore implements Store {
  private readonly reports = new Map<string, ReportPayload[]>();
  private readonly presets = new Map<
    string,
    { preset: AvatarPreset; updatedAt: number }
  >();
  private readonly limits = new Map<string, number>();

  async insertReport(
    report: ReportPayload,
    nowMs: number,
  ): Promise<AvatarPreset> {
    const list = this.reports.get(report.avatarId) ?? [];
    list.push(report);
    this.reports.set(report.avatarId, list);
    const preset = aggregatePreset(report.avatarId, list);
    if (!preset) {
      throw new Error('preset aggregation failed');
    }
    this.presets.set(report.avatarId, { preset, updatedAt: nowMs });
    return preset;
  }

  async listPresets(): Promise<PresetSummary[]> {
    return [...this.presets.entries()]
      .map(([avatarId, entry]) => ({
        avatarId,
        avatarName: entry.preset.avatarName,
        reportCount: entry.preset.reportCount,
        updatedAt: entry.updatedAt,
      }))
      .sort((a, b) => b.updatedAt - a.updatedAt);
  }

  async getPreset(avatarId: string): Promise<AvatarPreset | null> {
    return this.presets.get(avatarId)?.preset ?? null;
  }

  async consumeRateLimit(
    ipHash: string,
    config: RateLimitConfig,
    nowMs: number,
  ): Promise<{ allowed: boolean; remaining: number; retryAfterSec: number }> {
    const key = `${ipHash}:${windowId(nowMs, config.windowSec)}`;
    const current = this.limits.get(key) ?? 0;
    const result = evaluateRateLimit(current, config, nowMs);
    if (result.allowed) {
      this.limits.set(key, current + 1);
    }
    return result;
  }
}

export class D1Store implements Store {
  constructor(private readonly db: D1Database) {}

  async insertReport(
    report: ReportPayload,
    nowMs: number,
  ): Promise<AvatarPreset> {
    const id = crypto.randomUUID();
    await this.db
      .prepare(
        'INSERT INTO reports (id, avatar_id, avatar_name, identity_hash, payload, created_at) VALUES (?, ?, ?, ?, ?, ?)',
      )
      .bind(
        id,
        report.avatarId,
        report.avatarName,
        report.identityHash,
        JSON.stringify(report),
        nowMs,
      )
      .run();
    const rows = await this.db
      .prepare(
        'SELECT payload FROM reports WHERE avatar_id = ? ORDER BY created_at ASC',
      )
      .bind(report.avatarId)
      .all<{ payload: string }>();
    const reports = (rows.results ?? []).map(
      (row) => JSON.parse(row.payload) as ReportPayload,
    );
    const preset = aggregatePreset(report.avatarId, reports);
    if (!preset) {
      throw new Error('preset aggregation failed');
    }
    await this.db
      .prepare(
        'INSERT INTO presets (avatar_id, avatar_name, payload, report_count, updated_at) VALUES (?, ?, ?, ?, ?) ON CONFLICT(avatar_id) DO UPDATE SET avatar_name = excluded.avatar_name, payload = excluded.payload, report_count = excluded.report_count, updated_at = excluded.updated_at',
      )
      .bind(
        preset.avatarId,
        preset.avatarName,
        JSON.stringify(preset),
        preset.reportCount,
        nowMs,
      )
      .run();
    return preset;
  }

  async listPresets(): Promise<PresetSummary[]> {
    const rows = await this.db
      .prepare(
        'SELECT avatar_id, avatar_name, report_count, updated_at FROM presets ORDER BY updated_at DESC',
      )
      .all<{
        avatar_id: string;
        avatar_name: string;
        report_count: number;
        updated_at: number;
      }>();
    return (rows.results ?? []).map((row) => ({
      avatarId: row.avatar_id,
      avatarName: row.avatar_name,
      reportCount: row.report_count,
      updatedAt: row.updated_at,
    }));
  }

  async getPreset(avatarId: string): Promise<AvatarPreset | null> {
    const row = await this.db
      .prepare('SELECT payload FROM presets WHERE avatar_id = ?')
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
    const row = await this.db
      .prepare(
        'SELECT count FROM rate_limits WHERE ip_hash = ? AND window_id = ?',
      )
      .bind(ipHash, currentWindow)
      .first<{ count: number }>();
    const current = row?.count ?? 0;
    const result = evaluateRateLimit(current, config, nowMs);
    if (result.allowed) {
      await this.db
        .prepare(
          'INSERT INTO rate_limits (ip_hash, window_id, count) VALUES (?, ?, 1) ON CONFLICT(ip_hash, window_id) DO UPDATE SET count = count + 1',
        )
        .bind(ipHash, currentWindow)
        .run();
    }
    return result;
  }
}
