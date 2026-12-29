import { describe, expect, it } from 'vitest';
import {
  evaluateRateLimit,
  hashIp,
  normalizeClientIp,
  windowId,
} from '../src/rateLimit';

describe('rateLimit', () => {
  it('allows requests under the max', () => {
    const result = evaluateRateLimit(1, { max: 2, windowSec: 60 }, 1_000);
    expect(result.allowed).toBe(true);
    expect(result.remaining).toBe(1);
  });

  it('blocks requests over the max', () => {
    const result = evaluateRateLimit(3, { max: 2, windowSec: 60 }, 1_000);
    expect(result.allowed).toBe(false);
    expect(result.remaining).toBe(0);
    expect(result.retryAfterSec).toBeGreaterThan(0);
  });

  it('changes window ids over time', () => {
    expect(windowId(0, 60)).toBe(0);
    expect(windowId(60_000, 60)).toBe(1);
  });

  it('hashes the same ip stably', async () => {
    const a = await hashIp('1.2.3.4', 'salt');
    const b = await hashIp('1.2.3.4', 'salt');
    const c = await hashIp('1.2.3.4', 'other');
    expect(a).toBe(b);
    expect(a).not.toBe(c);
    expect(a).toHaveLength(64);
  });

  it('normalizes ipv6 addresses to a /64 prefix', () => {
    expect(normalizeClientIp('2001:db8:1:2:aaaa::1')).toBe(
      '2001:0db8:0001:0002::/64',
    );
    expect(normalizeClientIp('2001:db8:1:2:bbbb::2')).toBe(
      '2001:0db8:0001:0002::/64',
    );
    expect(normalizeClientIp('8.8.8.8')).toBe('8.8.8.8');
  });
});
