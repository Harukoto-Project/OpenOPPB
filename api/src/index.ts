import { createApp } from './app';
import { D1Store } from './store';
import { windowId } from './rateLimit';

export default {
  fetch(
    request: Request,
    env: Env,
    ctx: ExecutionContext,
  ): Response | Promise<Response> {
    const app = createApp({
      store: new D1Store(env.DB),
      salt: env.IP_HASH_SALT,
      rateLimit: {
        max: Number(env.RATE_LIMIT_MAX ?? 20),
        windowSec: Number(env.RATE_LIMIT_WINDOW_SEC ?? 3600),
      },
    });
    return app.fetch(request, env, ctx);
  },
  scheduled(
    _controller: ScheduledController,
    env: Env,
    ctx: ExecutionContext,
  ): void {
    const store = new D1Store(env.DB);
    const windowSec = Number(env.RATE_LIMIT_WINDOW_SEC ?? 3600);
    const current = windowId(
      Date.now(),
      Number.isFinite(windowSec) ? windowSec : 3600,
    );
    ctx.waitUntil(
      Promise.all([
        store.purgeRateLimits(current - 48),
        store.purgeUnpublished(Date.now() - 30 * 24 * 60 * 60 * 1000),
      ]),
    );
  },
};
