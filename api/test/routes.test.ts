import { describe, expect, it } from 'vitest';
import { createApp } from '../src/app';
import { MemoryStore } from '../src/store';
import { report, settings } from './fixtures';

function makeApp(max = 20) {
  const store = new MemoryStore();
  const app = createApp({
    store,
    salt: 'test-salt',
    rateLimit: { max, windowSec: 3600 },
    now: () => 1_700_000_000_000,
  });
  return { app, store };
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
    const response = await app.request(
      'http://localhost/services/oppb/reports',
      {
        method: 'POST',
        headers: {
          'content-type': 'application/json',
          'cf-connecting-ip': '1.1.1.1',
        },
        body: JSON.stringify({ avatarId: 'x' }),
      },
    );
    expect(response.status).toBe(400);
  });

  it('stores a report and rebuilds the preset', async () => {
    const { app } = makeApp();
    const first = await app.request('http://localhost/services/oppb/reports', {
      method: 'POST',
      headers: {
        'content-type': 'application/json',
        'cf-connecting-ip': '1.1.1.1',
      },
      body: JSON.stringify(
        report({ settings: settings({ colliderRadius: 0.03 }) }),
      ),
    });
    expect(first.status).toBe(201);
    const second = await app.request('http://localhost/services/oppb/reports', {
      method: 'POST',
      headers: {
        'content-type': 'application/json',
        'cf-connecting-ip': '1.1.1.1',
      },
      body: JSON.stringify(
        report({ settings: settings({ colliderRadius: 0.05 }) }),
      ),
    });
    expect(second.status).toBe(201);
    const presetResponse = await app.request(
      'http://localhost/services/oppb/presets/avatarhash01',
    );
    expect(presetResponse.status).toBe(200);
    const preset = (await presetResponse.json()) as {
      reportCount: number;
      settings: { colliderRadius: number };
    };
    expect(preset.reportCount).toBe(2);
    expect(preset.settings.colliderRadius).toBe(0.04);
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

  it('enforces per-ip rate limits', async () => {
    const { app } = makeApp(1);
    const headers = {
      'content-type': 'application/json',
      'cf-connecting-ip': '8.8.8.8',
    };
    const first = await app.request('http://localhost/services/oppb/reports', {
      method: 'POST',
      headers,
      body: JSON.stringify(report()),
    });
    const second = await app.request('http://localhost/services/oppb/reports', {
      method: 'POST',
      headers,
      body: JSON.stringify(report()),
    });
    expect(first.status).toBe(201);
    expect(second.status).toBe(429);
  });
});
