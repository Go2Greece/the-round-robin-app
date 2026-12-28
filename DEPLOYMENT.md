# Deploying The Round Robin to Cloudflare

Written 27 December 2026, against the Cloudflare documentation as it stood that day. Every
figure below was read off the official docs, not recalled. Nothing has been deployed, no DNS
has been touched and nothing has been bought.

## What the documentation actually says

| Fact | Source |
|---|---|
| Containers are generally available, on the **Workers Paid plan at $5/month**. There is **no free tier**. | `/containers/platform/pricing/` |
| Images must be built for **`linux/amd64`**. | `/containers/concepts/architecture/` |
| A container is reached **only through a Durable Object**, which is reached only through a Worker. There is no way to point a hostname straight at a container. | `/containers/concepts/architecture/` |
| `wrangler deploy` (or the newer `cf deploy`) **builds the image locally with Docker and pushes it** to `registry.cloudflare.com`. | `/containers/guides/image-management/` |
| Instance types: `lite` 1/16 vCPU 256 MiB 2 GB · `basic` 1/4 vCPU 1 GiB 4 GB · `standard-1` 1/2 vCPU 4 GiB 8 GB, up to `standard-4`. | `/containers/platform/limits/` |
| Billed per 10 ms **while actively running**; they sleep and scale to zero. Included monthly: 25 GiB-hours memory, 375 vCPU-minutes, 200 GB-hours disk. | `/containers/platform/pricing/` |
| Image size limit is the instance's disk; **50 GB total image storage per account**. | `/containers/platform/limits/` |
| **Build watch paths** limit builds to changed paths, and are set **in the dashboard** under Settings > Build > Build watch paths. Includes/excludes with `*` wildcards; excludes are evaluated first. | `/workers/ci-cd/builds/build-watch-paths/` |
| GitHub Actions needs an API token with the **`Edit Cloudflare Workers`** permission policy, plus `CLOUDFLARE_ACCOUNT_ID`. | `/workers/ci-cd/external-cicd/github-actions/` |
| **Remote MCP uses Streamable HTTP with OAuth. stdio is explicitly the *local*, same-machine transport.** | `/agents/model-context-protocol/` |

## The MCP server: what was done about it

Graham's call, asked twice: all four projects go to a hostname, the MCP included. So rather than
host the stdio server, which cannot work, the server was **given a second transport**.

It now runs either way from the same project. `RoundRobin__Transport=http` starts it as an
ASP.NET Core app serving Streamable HTTP, which is the transport a remote MCP client speaks;
anything else starts it on stdio exactly as before. The local setup is untouched and was
re-tested after the change.

**It is behind a bearer token, and this is the part to keep an eye on.** The tools behind that
hostname create lessons, and the server carries the ContentGeneration key, so whoever can reach
it can write to the content queue. The protocol's answer, and Cloudflare's, is OAuth with a
token per user that can be withdrawn. This has one shared secret that cannot be revoked without
a redeploy. It is the floor, not the finished answer. With no token set the server refuses every
request rather than running open, because an unset secret is far likelier to be a mistake than a
decision.

Measured, in the built container: `/health` answers 200 without a token so the readiness probe
works, and every other path answers 401 without one and 200 with it.

## The shape of each deployment

Each project becomes a Worker in front of a Durable Object in front of a container running the
ASP.NET Core app. That is the only route Cloudflare offers; the Worker is not optional.

```
  api.rr.approxee.eu   -> Worker -> Durable Object -> container: TheRoundRobin.Api
  admin.rr.approxee.eu -> Worker -> Durable Object -> container: TheRoundRobin.Admin
  mcp.rr.approxee.eu   -> Worker -> Durable Object -> container: TheRoundRobin.Mcp
  rr.approxee.eu       -> Worker -> Durable Object -> container: TheRoundRobin.Web
```

Four Workers, four containers, one repository, one solution. `TheRoundRobin` (the MAUI app) and
`TheRoundRobin.Api.Tests` are never built into any image.

**One packaging catch.** `TheRoundRobin.Admin.csproj` copies `core.js`, the templates, `app.css`
and the Fira fonts out of `TheRoundRobin/Resources/Raw` at build time, for the lesson preview.
There is no ProjectReference, so this is invisible to the solution graph. Two things follow, and
both are done: the Admin's Docker build context is the repository root, and its workflow watches
`TheRoundRobin/Resources/Raw/**` as well as its own folder, so a new template cannot be live in
the app and stale in the preview.

## Done, and proved by running it

1. **Four Dockerfiles**, one per project: multi-stage, `linux/amd64`, non-root, port 8080.
   All four build. The API's and the MCP's would not build in the authoring container because of
   a TLS fault in its own package proxy, so they were built again with that container's CA
   installed, which proved the Dockerfiles themselves are sound. Neither workaround is in the
   committed files; GitHub Actions has clean Internet and needs none.
2. **`.dockerignore`** at the repository root, excluding the MAUI project (bar the Resources/Raw
   the Admin needs) and the test project from every image.
3. **Four Workers**, in `deploy/rr-api`, `rr-admin`, `rr-web`, `rr-mcp`. Each starts its
   container, waits for `/health`, and forwards. One named Durable Object instance per site, so a
   site is one container and not one per visitor.
4. **Four GitHub Actions workflows**, each with its own `paths:` filter. On `main` only, plus
   manual dispatch, so nothing deploys off a working branch. The API's runs the 105 tests against
   a MongoDB service container first and will not deploy a red build.
5. **`/health` on all four apps.** The docs warn that `running` turns true before the server is
   listening, so the probe is not optional. The MCP's needed an exemption inside the token
   middleware rather than ahead of it: measured, it answered 401 until that was fixed, which
   would have left the container never ready.
6. **Configuration by environment variable.** The Worker passes only named variables into the
   container and drops any that are unset, rather than passing the string "undefined" for
   ASP.NET Core to read as a real value. No secret is in the repository.

**Measured, locally, in the built images:** the API answers `/health` and serves the six vendors
from MongoDB; the Web answers; the Admin image carries the renderer copied from the MAUI project;
the MCP answers `/health` without a token and 401/200 without and with one.

## What only you can do

1. **Put the account on the Workers Paid plan.** $5/month. Containers do not exist without it.
2. **Add the zone.** `approxee.eu` has to be a zone in the account, with its nameservers at
   Cloudflare, before any custom hostname works.
3. **Create the API token.** Dashboard, Account API tokens, Create Token, Custom, permission
   policy **Edit Cloudflare Workers**, scoped to this account. Give me nothing: put it straight
   into the GitHub repository secrets as `CLOUDFLARE_API_TOKEN`, with `CLOUDFLARE_ACCOUNT_ID`
   beside it.
4. **Attach the custom domains** to each Worker after its first deploy, which also creates the
   DNS records.
5. **Set the production secrets** on each Worker: the Mongo connection string, the three API keys
   and the Admin password hash. These never enter the repository.
6. **Allow Atlas to accept the connection.** Cloudflare containers do not have fixed egress
   addresses, so the Atlas access list needs whatever Atlas and Cloudflare support between them.
   *This is the one item I have not yet verified and it could block the API deployment.*

## Order, and what "verified" means at each step

1. **API** to `api.rr.approxee.eu`. Verified when `/api/vendors` answers over HTTPS from outside and
   returns the six vendors from Atlas.
2. **Admin** to `admin.rr.approxee.eu`. Verified when you can sign in and the Lessons page lists the
   real lessons through the hosted API.
3. **MCP** stays local, repointed at the hosted API. Verified when `list_vendors` answers.
4. **Web** to `rr.approxee.eu`. Verified when the page renders with its diagram.

Then, and only then, `apiBase` in the app moves to `https://api.rr.approxee.eu` and
`usesCleartextTraffic` comes off.

## Rough cost

A container is billed only while awake. The included allowance is 25 GiB-hours of memory a month,
which is about 25 hours of a `basic` instance. These are low-traffic sites, so most of the month
they will be asleep; overage is about $0.009 per GiB-hour. A `basic` instance that never slept
would be roughly $7 a month. Expect the three together to sit well under that in practice, on top
of the $5 plan, but it is usage-based and I cannot promise a figure.

## Decisions still open

- **Instance type.** `lite` is 256 MiB, which ASP.NET Core will find tight. `basic` at 1 GiB is
  the safe choice and the one I would pick unless you want to measure.
- **`TheRoundRobin.Web` is one page.** It is MVC, so it needs a container as it stands. If it
  stays one page, it could be static assets on a Worker instead, with no container and no cost at
  all. Worth deciding before I write its Dockerfile.
- **GitHub Actions or Workers Builds.** Actions keeps the path filters in the repository and works
  the same for all three. Workers Builds is less to maintain but the watch paths are a dashboard
  setting per Worker. I would use Actions.

## What actually happened on the first deployment, 27 December 2026

All four Workers were created through the dashboard: **Create application → From Git repository**,
one per project, each pointed at `Go2Greece/the-round-robin-app` with its own root directory.
Deploy command `npx wrangler deploy`, build command empty, preview builds off.

They build from **`main`**, because the dashboard's import flow offers no branch field, so this
branch was merged to main before the first build could find anything to compile.

**Live and verified from outside Cloudflare:**

| Worker | /health | |
|---|---|---|
| rr-api | 200 | and `/api/vendors` returns the six real vendors from Atlas |
| rr-admin | 200 | |
| rr-web | 200 | |
| rr-mcp | 200 | token path still outstanding, see below |

That is the whole chain proved: Cloudflare → Worker → Durable Object → container → .NET → Atlas.

### Three things that cost time, recorded so they do not cost it twice

**The root directory must not start with a slash.** The dashboard accepts `/deploy/rr-api` and
then every build fails with `Failed: root directory not found`. It wants `deploy/rr-api`.

**A secret added after a container is running does not reach it.** The container keeps running
across Worker configuration changes and only reads its environment when it starts fresh. The MCP
server was still answering "This server has no auth token configured" long after the token was
saved, because its container had never restarted. Worse, every attempt to test it reset the
five-minute inactivity timer and kept it alive. A redeploy rolls the container; polling it does
the opposite of what you want.

**Adding a secret does not restart the container.** Saving one in the dashboard creates a new
Worker version, listed as a **Dashboard** deployment, and the container keeps running with the
environment it started with. Only a **Build** deployment rolls it. The Admin went on reporting
"No administrator password is configured" through four saved secrets for exactly this reason.
Push a commit, or retry the last Build deployment; a Dashboard row's menu offers only View logs.

**Set a secret as Secret, not Variable.** `Mongo__ConnectionString` went in as a plain variable
first and its value was then displayed in full on the settings page.

### Atlas, as it actually stands

Three lessons, not the four in `database/seed.js`: `f5-vs-precedence` is Published,
`f5-oneconnect` is Approved and `f5-two-connetion` is a Draft. Only the published one reaches the
app, which is why `/api/insights` returns one row and `/api/insights/f5-oneconnect` is a 404.
That is the status rule working, not a fault. All four templates are in `rr_templates`.

Atlas network access is open to `0.0.0.0/0`, because Cloudflare Containers have no static egress
address and nothing in the documentation offers one. The database user and TLS are the whole
boundary.
