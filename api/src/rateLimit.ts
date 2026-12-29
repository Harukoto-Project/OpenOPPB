import type { RateLimitConfig, RateLimitResult } from './types';

export function windowId(nowMs: number, windowSec: number): number {
  return Math.floor(nowMs / 1000 / windowSec);
}

export function evaluateRateLimit(
  currentCount: number,
  config: RateLimitConfig,
  nowMs: number,
): RateLimitResult {
  const allowed = currentCount < config.max;
  const nextCount = allowed ? currentCount + 1 : currentCount;
  const windowStartSec = windowId(nowMs, config.windowSec) * config.windowSec;
  const retryAfterSec = Math.max(
    1,
    windowStartSec + config.windowSec - Math.floor(nowMs / 1000),
  );
  return {
    allowed,
    remaining: Math.max(0, config.max - nextCount),
    retryAfterSec,
  };
}

export async function hashIp(ip: string, salt: string): Promise<string> {
  const data = new TextEncoder().encode(`${salt}:${ip}`);
  const digest = await crypto.subtle.digest('SHA-256', data);
  const bytes = new Uint8Array(digest);
  let hex = '';
  for (const byte of bytes) {
    hex += byte.toString(16).padStart(2, '0');
  }
  return hex;
}
