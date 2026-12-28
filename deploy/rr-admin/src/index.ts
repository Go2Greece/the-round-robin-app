/**
 * TheRoundRobin.Admin, behind a Worker and a Durable Object.
 *
 * Every request goes to one named Durable Object, so one container serves the site rather than
 * one per caller. The Durable Object starts the container on the first request, waits for its
 * health endpoint, and forwards everything after that.
 *
 * Secrets never appear here. They are Worker secrets, set with `wrangler secret put`, and are
 * handed to the container as environment variables when it starts.
 */
import { DurableObject } from "cloudflare:workers";

const PORT = 8080;

// How long the container stays up after the Durable Object goes quiet. Billing is per 10ms of
// running time, so this is the dial between cost and cold starts. Five minutes keeps a working
// session warm without paying for an idle night.
const INACTIVITY_TIMEOUT_MS = 5 * 60 * 1000;

interface Env {
  // Set by "version_metadata" in wrangler.jsonc: {id, tag, timestamp} for the deployed
  // version. Its id changes on every deployment, which is what makes a code change restart
  // the container.
  CF_VERSION: { id: string; tag?: string; timestamp?: string };
  ADMIN_CONTAINER: DurableObjectNamespace<AdminContainer>;
  AdminApi__BaseAddress: string;
  AdminApi__BaseUrl: string;
  AdminApi__ReadOnlyKey: string;
  AdminApi__ReadWriteKey: string;
  AdminAuthentication__PasswordHash: string;
}

export class AdminContainer extends DurableObject<Env> {
  private starting: Promise<void> | undefined;
  private monitoring: Promise<void> | undefined;

  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    const container = ctx.container;
    if (container?.running) {
      // The Durable Object can restart while its container keeps running; put the timeout back.
      void ctx.blockConcurrencyWhile(() => container.setInactivityTimeout(INACTIVITY_TIMEOUT_MS));
      this.observeExit();
    }
  }

  async fetch(request: Request): Promise<Response> {
    // One shared start, so a burst of requests does not start the container several times.
    this.starting ??= this.startAndWaitForPort().finally(() => { this.starting = undefined; });
    await this.starting;

    const original = new URL(request.url);

    const url = new URL(request.url);
    url.protocol = "http:";
    url.host = "container";
    const forwarded = new Request(url, request);
    forwarded.headers.delete("host");

    // The line above is why these two are needed. Rewriting the host to "container" is how the
    // request is addressed to the container, but ASP.NET Core then believes that IS the site's
    // address and builds absolute URLs from it: the Admin's sign-in redirect came back as
    // http://container/Account/Login and the browser could not follow it. These carry the real
    // host and scheme, and UseForwardedHeaders in each app reads them back.
    forwarded.headers.set("X-Forwarded-Host", original.host);
    forwarded.headers.set("X-Forwarded-Proto", original.protocol.replace(":", ""));

    return this.ctx.container!.getTcpPort(PORT).fetch(forwarded);
  }

  private async startAndWaitForPort(): Promise<void> {
    const container = this.ctx.container!;

    // A container reads its environment once, when it starts, and then keeps running across
    // Worker deployments. So a secret added in the dashboard never reached the process: the
    // Admin went on reporting "No administrator password is configured" through four correctly
    // named secrets, and the MCP server insisted it had no auth token, in both cases because
    // the container predated them. Waiting for the five-minute idle timeout does not help
    // either, since every request to check whether it worked resets that timer.
    //
    // So the fingerprint of what we would pass is stored beside the container. When it differs
    // from the one the running container was started with, the container is stopped and started
    // again with the new values. A secret change now takes effect on the next request.
    const wanted = this.containerEnv();

    // The deployed version's id is part of the fingerprint, not just the environment. A new
    // build publishes a new Worker and a new container image, but changes nothing about the
    // environment, so an environment-only fingerprint matched and the Durable Object went on
    // reusing the container built from the PREVIOUS image. That is exactly how the Templates
    // module deployed, reported Ready, and did not exist at runtime: the API answered 404 for
    // a route that was sitting in the deployed image. Including the version id costs one
    // restart per deployment, which is the thing a deployment is supposed to do.
    const version =
      ((this.env as Record<string, unknown>).CF_VERSION as { id?: string } | undefined)?.id ?? "unknown";
    const fingerprint = await sha256(JSON.stringify([version, ...Object.entries(wanted).sort()]));
    const started = await this.ctx.storage.get<string>("containerFingerprint");

    // Two cases restart it. The obvious one is a fingerprint that no longer matches. The other
    // is no fingerprint at all beside a running container, which is what happens the first time
    // this code meets a container started by an older version of the Worker: its environment is
    // unknown and probably stale, so it is replaced once rather than trusted forever. Without
    // that second case the fingerprint is never written for such a container and the check can
    // never fire, which is exactly the hole that left the Admin on localhost:5080 through four
    // correct secrets and several deployments.
    if (container.running && started !== fingerprint) {
      await container.destroy();
    }

    // Written whether or not a container had to be started, so the next request has something
    // to compare against.
    await this.ctx.storage.put("containerFingerprint", fingerprint);

    if (!container.running) {
      container.start({
        image: container.images.base,
        // "basic" is 1/4 vCPU, 1 GiB, 4 GB disk. "lite" is 256 MiB, which ASP.NET Core will
        // find tight. Raise this before reaching for anything cleverer if it runs short.
        instance: "basic",
        // The app reaches MongoDB Atlas (and, for the Admin, the API), so it needs the Internet.
        enableInternet: true,
        env: wanted,
      });
    }
    this.observeExit();
    await container.setInactivityTimeout(INACTIVITY_TIMEOUT_MS);

    // running means startup was asked for, not that the server is listening. The docs are
    // explicit about this, so the readiness probe is not optional.
    const port = container.getTcpPort(PORT);
    for (let attempt = 0; attempt < 100; attempt++) {
      try {
        const response = await port.fetch("http://container/health", { signal: AbortSignal.timeout(1000) });
        await response.body?.cancel();
        if (response.ok) return;
      } catch {
        // Not listening yet. Only the probe is retried.
      }
      await scheduler.wait(200);
    }
    throw new Error("TheRoundRobin.Admin did not become ready on port " + PORT);
  }

  private observeExit(): void {
    if (this.monitoring) return;
    this.monitoring = this.ctx.container!.monitor()
      .then(() => console.log("Container exited"))
      .catch((error: unknown) => console.error("Container failed:", error))
      .finally(() => { this.monitoring = undefined; });
    this.ctx.waitUntil(this.monitoring);
  }

  /** What this Durable Object knows about the build it is running. See the /__build route. */
  async buildInfo(): Promise<{
    workerVersion: string | null;
    versionBindingPresent: boolean;
    containerFingerprint: string | null;
    containerRunning: boolean;
  }> {
    const version =
      ((this.env as Record<string, unknown>).CF_VERSION as { id?: string } | undefined)?.id ?? null;
    const stored = await this.ctx.storage.get<string>("containerFingerprint");
    // A plain object, not a Response: this crosses a Durable Object RPC boundary, and a plain
    // object is the thing that is certain to survive it.
    return {
      // null means the version_metadata binding is not arriving, in which case the fingerprint
      // cannot notice a code change and a container would be reused across deployments.
      workerVersion: version,
      versionBindingPresent: version !== null,
      containerFingerprint: stored ? stored.slice(0, 12) : null,
      containerRunning: this.ctx.container?.running ?? false
    };
  }

  private containerEnv(): Record<string, string> {
    const e = this.env as Record<string, unknown>;
    const out: Record<string, string> = {};
    // Only the names below cross into the container, and a missing one is left out rather than
    // passed as "undefined", which ASP.NET Core would read as a real value.
    for (const key of CONTAINER_ENV) {
      const value = e[key];
      if (typeof value === "string" && value.length > 0) out[key] = value;
    }

    // The option the Admin actually binds is AdminApi:BaseAddress. If only the older name is
    // set, carry it across, so the container is configured either way.
    if (!out["AdminApi__BaseAddress"] && out["AdminApi__BaseUrl"]) {
      out["AdminApi__BaseAddress"] = out["AdminApi__BaseUrl"];
    }
    delete out["AdminApi__BaseUrl"];

    return out;
  }
}

const CONTAINER_ENV = [
  "AdminApi__BaseAddress",
  // Accepted as well, and copied onto BaseAddress below. I first told Graham to name this secret
  // AdminApi__BaseUrl, which is not what AdminApiOptions reads, and the dashboard still holds
  // that name. Taking either one means the deployment does not depend on which of us renames
  // first, and costs nothing once both agree.
  "AdminApi__BaseUrl",
  "AdminApi__ReadOnlyKey",
  "AdminApi__ReadWriteKey",
  "AdminAuthentication__PasswordHash",
] as const;

export default {
  async fetch(request: Request, env: Env): Promise<Response> {
    // One named instance, so the site is one container rather than one per visitor.
    // Bumped deliberately. A container keeps running across Worker deployments and reads its
    // environment only when it starts, so secrets added later never reached the process; naming
    // a new Durable Object is the one move that is certain to give us a container that has
    // never run. Bump the suffix again if a secret ever has to be forced through.
    // Which build is actually running, answered by the Worker without waking the container.
    // Needed because "deployed" and "running" are different things here: a container survives
    // a deployment, and today a build went Ready while the previous image went on serving. It
    // reports no secret: the version id is public in the dashboard, and the fingerprint is a
    // hash shown only as a prefix, enough to tell "same as before" from "changed".
    if (new URL(request.url).pathname === "/__build") {
      const o = env.ADMIN_CONTAINER.get(env.ADMIN_CONTAINER.idFromName("singleton-2"));
      return Response.json(await o.buildInfo());
    }

    const id = env.ADMIN_CONTAINER.idFromName("singleton-2");
    return env.ADMIN_CONTAINER.get(id).fetch(request);
  },
} satisfies ExportedHandler<Env>;

// The values never leave the Worker: only a digest of them is stored, so reading Durable Object
// storage tells you whether the secrets changed, not what they are.
async function sha256(text: string): Promise<string> {
  const digest = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(text));
  return [...new Uint8Array(digest)].map(b => b.toString(16).padStart(2, "0")).join("");
}
