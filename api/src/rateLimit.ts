import type { RateLimitConfig, RateLimitResult } from './types';

export function windowId(nowMs: number, windowSec: number): number {
  return Math.floor(nowMs / 1000 / windowSec);
}

export function evaluateRateLimit(
  countAfterIncrement: number,
  config: RateLimitConfig,
  nowMs: number,
): RateLimitResult {
  const allowed = countAfterIncrement <= config.max;
  const windowStartSec = windowId(nowMs, config.windowSec) * config.windowSec;
  const retryAfterSec = Math.max(
    1,
    windowStartSec + config.windowSec - Math.floor(nowMs / 1000),
  );
  return {
    allowed,
    remaining: Math.max(0, config.max - countAfterIncrement),
    retryAfterSec,
  };
}

export function normalizeClientIp(ip: string): string {
  const value = ip.trim().toLowerCase();
  if (value.startsWith('::ffff:') && value.includes('.')) {
    return value.slice('::ffff:'.length);
  }
  if (!value.includes(':')) {
    return value;
  }
  const expanded = expandIpv6(value);
  if (!expanded) {
    return value;
  }
  return `${expanded.slice(0, 4).join(':')}::/64`;
}

function expandIpv6(ip: string): string[] | null {
  const bare = ip.split('%')[0] ?? ip;
  const halves = bare.split('::');
  if (halves.length > 2) {
    return null;
  }
  const left = halves[0] ? halves[0].split(':') : [];
  const right = halves.length === 2 && halves[1] ? halves[1].split(':') : [];
  const padded = (part: string) => part.padStart(4, '0');
  if (halves.length === 1) {
    if (left.length !== 8) {
      return null;
    }
    return left.map(padded);
  }
  const missing = 8 - left.length - right.length;
  if (missing < 0) {
    return null;
  }
  return [...left, ...Array.from({ length: missing }, () => '0'), ...right].map(
    padded,
  );
}

export async function hashIp(ip: string, salt: string): Promise<string> {
  const data = new TextEncoder().encode(`${salt}:${normalizeClientIp(ip)}`);
  const digest = await crypto.subtle.digest('SHA-256', data);
  const bytes = new Uint8Array(digest);
  let hex = '';
  for (const byte of bytes) {
    hex += byte.toString(16).padStart(2, '0');
  }
  return hex;
}
