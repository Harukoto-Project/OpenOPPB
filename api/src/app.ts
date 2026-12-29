import { Hono } from 'hono';
import { cors } from 'hono/cors';
import { clampReport } from './clamp';
import { hashIp } from './rateLimit';
import type { Store } from './store';
import type { RateLimitConfig } from './types';
import { parseReport, validateAvatarId } from './validate';

export type AppBindings = {
  IP_HASH_SALT?: string;
  RATE_LIMIT_MAX?: string;
  RATE_LIMIT_WINDOW_SEC?: string;
};

export type AppOptions = {
  store: Store;
  salt?: string;
  rateLimit?: RateLimitConfig;
  now?: () => number;
};

export function createApp(options: AppOptions) {
  const app = new Hono<{ Bindings: AppBindings }>().basePath('/services/oppb');
  app.use('*', cors());

  app.get('/health', (c) => c.json({ ok: true }));

  app.get('/presets', async (c) => {
    const presets = await options.store.listPresets();
    return c.json({ presets });
  });

  app.get('/presets/:avatarId', async (c) => {
    const avatarId = c.req.param('avatarId');
    if (!validateAvatarId(avatarId)) {
      return c.json({ error: 'avatarId is invalid' }, 400);
    }
    const preset = await options.store.getPreset(avatarId);
    if (!preset) {
      return c.json({ error: 'preset not found' }, 404);
    }
    return c.json(preset);
  });

  app.post('/reports', async (c) => {
    const nowMs = options.now ? options.now() : Date.now();
    const ip =
      c.req.header('cf-connecting-ip') ??
      c.req.header('x-forwarded-for')?.split(',')[0]?.trim() ??
      '0.0.0.0';
    const salt = options.salt ?? c.env?.IP_HASH_SALT ?? 'openoppb-dev-salt';
    const max = Number(options.rateLimit?.max ?? c.env?.RATE_LIMIT_MAX ?? 20);
    const windowSec = Number(
      options.rateLimit?.windowSec ?? c.env?.RATE_LIMIT_WINDOW_SEC ?? 3600,
    );
    const ipHash = await hashIp(ip, salt);
    const limit = await options.store.consumeRateLimit(
      ipHash,
      {
        max: Number.isFinite(max) ? max : 20,
        windowSec: Number.isFinite(windowSec) ? windowSec : 3600,
      },
      nowMs,
    );
    if (!limit.allowed) {
      return c.json({ error: 'rate limit exceeded' }, 429, {
        'Retry-After': String(limit.retryAfterSec),
      });
    }

    let body: unknown;
    try {
      body = await c.req.json();
    } catch {
      return c.json({ error: 'invalid json' }, 400);
    }

    const parsed = parseReport(body);
    if (!parsed.ok) {
      return c.json({ error: parsed.error }, 400);
    }

    const clamped = clampReport(parsed.value);
    const preset = await options.store.insertReport(clamped, nowMs);
    return c.json({ ok: true, preset }, 201);
  });

  return app;
}
