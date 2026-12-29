import { createApp } from './app';
import { D1Store } from './store';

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
};
