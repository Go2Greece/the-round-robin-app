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

## The one place the intended structure does not work

`TheRoundRobin.Mcp` **cannot be deployed to `mcp.rr.proxy.com` as it stands.** It is a stdio
process: a client starts it and talks to it over standard input and output. The documentation is
explicit that stdio is for clients and servers on the same machine, and that a remote server
speaks Streamable HTTP and authorises with OAuth. Hosting it is not configuration, it is a
rewrite: a new HTTP transport, an OAuth provider, and a per-user authorisation story that does
not exist yet.

**Recommendation: leave the MCP server local and give it the hosted API's address.** It already
works that way. `RoundRobin__ApiBase` becomes `https://api.rr.proxy.com` and nothing else
changes. It runs on the machine of whoever is authoring lessons, which is the right place for it:
it holds the ContentGeneration key, and that key should not be sitting on a public hostname.

That drops the deployment from four projects to three.

## The shape of each deployment

Each deployed project becomes a Worker in front of a Durable Object in front of a container
running the ASP.NET Core app. That is the only route Cloudflare offers; the Worker is not
optional.

```
  api.rr.proxy.com   -> Worker -> Durable Object -> container: TheRoundRobin.Api
  admin.rr.proxy.com -> Worker -> Durable Object -> container: TheRoundRobin.Admin
  rr.proxy.com       -> Worker -> Durable Object -> container: TheRoundRobin.Web
```

Three Workers, three containers, one repository, one solution. `TheRoundRobin` (the MAUI app) and
`TheRoundRobin.Api.Tests` are never built into any image.

**One packaging catch.** `TheRoundRobin.Admin.csproj` copies `core.js`, the templates, `app.css`
and the Fira fonts out of `TheRoundRobin/Resources/Raw` at build time, for the lesson preview.
There is no ProjectReference, so this is invisible to the solution graph, but the Admin's Docker
build context has to include that folder or the preview silently falls back (it warns, it does not
fail). The MAUI project is still not deployed; some of its files travel with the Admin.

## What I can do without you

1. A `Dockerfile` per deployed project: multi-stage, SDK image to build, ASP.NET runtime to run,
   `--platform=linux/amd64`, non-root, listening on the port the container expects.
2. A `.dockerignore` per project, so build contexts stay small and the MAUI and test projects
   never enter an image.
3. A Worker and its configuration per project, with the container binding, instance type and
   sleep timeout.
4. GitHub Actions workflows, one per project, each with a `paths:` filter so only the changed
   project rebuilds. This is the alternative to dashboard build watch paths and it lives in the
   repository where it can be reviewed in a diff.
5. Health endpoints and a readiness check, since the docs warn that `running` turns true before
   the process accepts traffic.
6. Configuration moved off user secrets onto environment variables and Workers secrets, with the
   connection string and the three API keys named but never valued in the repository.
7. A local `docker build` of each image to prove it compiles and starts before you ever deploy.

## What only you can do

1. **Put the account on the Workers Paid plan.** $5/month. Containers do not exist without it.
2. **Add the zone.** `proxy.com` has to be a zone in the account, with its nameservers at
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

1. **API** to `api.rr.proxy.com`. Verified when `/api/vendors` answers over HTTPS from outside and
   returns the six vendors from Atlas.
2. **Admin** to `admin.rr.proxy.com`. Verified when you can sign in and the Lessons page lists the
   real lessons through the hosted API.
3. **MCP** stays local, repointed at the hosted API. Verified when `list_vendors` answers.
4. **Web** to `rr.proxy.com`. Verified when the page renders with its diagram.

Then, and only then, `apiBase` in the app moves to `https://api.rr.proxy.com` and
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
