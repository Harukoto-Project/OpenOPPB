import { describe, expect, it } from 'vitest';
import { createApp } from '../src/app';
import { MemoryStore } from '../src/store';
import { report, settings } from './fixtures';

function makeApp(max = 20, salt: string | undefined = 'test-salt') {
  const store = new MemoryStore();
  const app = createApp({
    store,
    salt,
    rateLimit: { max, windowSec: 3600 },
    now: () => 1_700_000_000_000,
  });
  return { app, store };
}

async function postReport(
  app: ReturnType<typeof createApp>,
  ip: string,
  body: unknown,
) {
  return app.request('http://localhost/services/oppb/reports', {
    method: 'POST',
    headers: {
      'content-type': 'application/json',
      'cf-connecting-ip': ip,
    },
    body: JSON.stringify(body),
  });
}

describe('routes', () => {
  it('returns health under the service base path', async () => {
    const { app } = makeApp();
    const response = await app.request('http://localhost/services/oppb/health');
    expect(response.status).toBe(200);
    expect(await response.json()).toEqual({ ok: true });
  });

  it('rejects invalid reports', async () => {
    const { app } = makeApp();
    const response = await postReport(app, '1.1.1.1', { avatarId: 'x' });
    expect(response.status).toBe(400);
  });

  it('keeps a preset unpublished until three distinct senders report', async () => {
    const { app } = makeApp();
    const first = await postReport(
      app,
      '1.1.1.1',
      report({ settings: settings({ colliderRadius: 0.03 }) }),
    );
    expect(first.status).toBe(201);
    const unpublished = await app.request(
      'http://localhost/services/oppb/presets/avatarhash01',
    );
    expect(unpublished.status).toBe(404);
    const secondSameSender = await postReport(
      app,
      '1.1.1.1',
      report({ settings: settings({ colliderRadius: 0.09 }) }),
    );
    expect(secondSameSender.status).toBe(201);
    const stillHidden = await app.request(
      'http://localhost/services/oppb/presets/avatarhash01',
    );
    expect(stillHidden.status).toBe(404);
    await postReport(
      app,
      '1.1.1.2',
      report({ settings: settings({ colliderRadius: 0.05 }) }),
    );
    await postReport(
      app,
      '1.1.1.3',
      report({ settings: settings({ colliderRadius: 0.07 }) }),
    );
    const presetResponse = await app.request(
      'http://localhost/services/oppb/presets/avatarhash01',
    );
    expect(presetResponse.status).toBe(200);
    const preset = (await presetResponse.json()) as {
      reportCount: number;
      settings: { colliderRadius: number };
    };
    expect(preset.reportCount).toBe(3);
    expect(preset.settings.colliderRadius).toBe(0.07);
    const listResponse = await app.request(
      'http://localhost/services/oppb/presets',
    );
    const list = (await listResponse.json()) as {
      presets: Array<{ avatarId: string }>;
    };
    expect(list.presets[0]?.avatarId).toBe('avatarhash01');
  });

  it('returns 404 for missing presets', async () => {
    const { app } = makeApp();
    const response = await app.request(
      'http://localhost/services/oppb/presets/avatarhash99',
    );
    expect(response.status).toBe(404);
  });

  it('limits new avatars per sender', async () => {
    const { app } = makeApp(40);
    for (let index = 0; index < 32; index += 1) {
      const avatarId = `avatarhash${String(index).padStart(2, '0')}`;
      const response = await postReport(
        app,
        '8.8.4.4',
        report({ avatarId, identityHash: avatarId }),
      );
      expect(response.status).toBe(201);
    }
    const blocked = await postReport(
      app,
      '8.8.4.4',
      report({ avatarId: 'avatarhash32', identityHash: 'avatarhash32' }),
    );
    expect(blocked.status).toBe(409);
    expect(await blocked.json()).toEqual({ error: 'avatar limit exceeded' });
    const updated = await postReport(
      app,
      '8.8.4.4',
      report({ avatarId: 'avatarhash00', identityHash: 'avatarhash00' }),
    );
    expect(updated.status).toBe(201);
  });

  it('enforces per-ip rate limits', async () => {
    const { app } = makeApp(1);
    const first = await postReport(app, '8.8.8.8', report());
    const second = await postReport(app, '8.8.8.8', report());
    expect(first.status).toBe(201);
    expect(second.status).toBe(429);
  });

  it('groups ipv6 clients by /64 for rate limits', async () => {
    const { app } = makeApp(1);
    const first = await postReport(app, '2001:db8:1:2:aaaa::1', report());
    const second = await postReport(app, '2001:db8:1:2:bbbb::2', report());
    expect(first.status).toBe(201);
    expect(second.status).toBe(429);
  });

  it('rejects reports when the salt is missing', async () => {
    const store = new MemoryStore();
    const app = createApp({
      store,
      rateLimit: { max: 20, windowSec: 3600 },
    });
    const response = await postReport(app, '1.1.1.1', report());
    expect(response.status).toBe(503);
  });

  it('rejects oversized bodies', async () => {
    const { app } = makeApp();
    const response = await app.request(
      'http://localhost/services/oppb/reports',
      {
        method: 'POST',
        headers: {
          'content-type': 'application/json',
          'cf-connecting-ip': '9.9.9.9',
        },
        body: `{"pad":"${'a'.repeat(70_000)}"}`,
      },
    );
    expect(response.status).toBe(413);
  });
});
