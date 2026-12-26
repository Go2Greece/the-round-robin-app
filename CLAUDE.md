# The Round Robin: project notes

Read this first. It records what exists, the decisions already made, and what is still open.
The owner is Graham (APPROXEE). He works in Visual Studio 2026 on Windows with .NET 10.

## The product

An Android app: one 60 to 90 second technical insight per selected vendor per working day, plus urgent
security alerts, for application delivery, networking and security engineers. Independent of every vendor.
The name is "The Round Robin", never "Round Robin".

Do not redesign the business model, add subscription tiers, invent features or make architectural decisions
without asking. Treat unresolved decisions as unresolved.

## The solution (TheRoundRobin.sln)

| Project | What it is |
|---|---|
| `TheRoundRobin` | The Android app. .NET MAUI shell (C#) with one WebView that loads a plain HTML/CSS/JS app from `Resources/Raw`. |
| `TheRoundRobin.Api` | Read-only C# Web API (ASP.NET Core, controllers) over MongoDB. Port 5080 locally. |
| `TheRoundRobin.Api.Tests` | xUnit tests that start the real API in memory and call every address against real Atlas. |
| `TheRoundRobin.Web` | The promotional website. ASP.NET Core MVC (C#), one page. Port 5090 locally. |
| `TheRoundRobin.Admin` | The internal administration panel. ASP.NET Core MVC (C#). Port 5100 locally. |
| `TheRoundRobin.Mcp` | An MCP server, so a model can author content directly. Empty: no tools yet. |
| `database/` | `seed.js` (sample data, run from mongosh) and `CONTENT.md` (how to write an insight). |

## Decisions made

- **Templates live in the app, insights are data.** An insight document names a template (`connection-flow`
  or `worked-table`) and supplies its content. No HTML, images or video in the database. A new kind of
  diagram means a new template file in `Resources/Raw/js/templates/` and an app update.
- **Web app inside the WebView uses classic scripts only.** No ES modules and no fetch of local files,
  because it loads from `file://`. Bundled data files are `.js` that assign to `RR.data.*`.
- **Content source.** `Resources/Raw/js/remote.js` asks the API on start (`RR.config.apiBase`, currently
  `http://10.0.2.2:5080`, the emulator's route to the PC). If the API answers, bundled sample data is
  replaced. If not, the app uses the bundled data. A thin line at the top of the app is green for live,
  grey for sample; Profile shows the reason.
- **Database.** MongoDB Atlas, cluster `cluster0.2qvgspj.mongodb.net`, database `Go2Greece` (shared with
  another product for now, to avoid paying for a second cluster). Every collection is prefixed `rr_`:
  `rr_vendors`, `rr_insights`, `rr_alerts`, `rr_users`, `rr_user_insights`, `rr_devices`,
  `rr_subscriptions`, `rr_payment_events`, `rr_legal_documents`. Never touch a collection without the prefix.
  Database user: `gm_rr_mattingley`. Preferences live inside the user document.
- **Secrets.** The connection string is in Manage User Secrets on `TheRoundRobin.Api`
  (`Mongo:ConnectionString`). The admin password hash is in Manage User Secrets on
  `TheRoundRobin.Admin` (`AdminAuthentication:PasswordHash`); `appsettings.json` ships it empty.
  Generate one with `dotnet run --project TheRoundRobin.Admin -- hash "<password>"`.
  The two administration API keys are in Manage User Secrets on both projects: `ApiKeys:ReadOnly` and
  `ApiKeys:ReadWrite` on the API, the same two values as `AdminApi:ReadOnlyKey` and
  `AdminApi:ReadWriteKey` on the Admin. Generate each with `openssl rand -hex 32`.
  Never put a password or a key in the repository or in chat. `Password*.txt` is ignored.
- **Hosting target.** Cloudflare. The C# API runs in a Cloudflare Container with a small Worker in front.
  Not built yet: no Dockerfile, no Worker.
- **Language.** C# throughout. (Razor and MAUI have no VB support.)
- **Header rule.** The app header contains only the back control where needed, the robin, the wordmark and
  the bell. Page titles go on a small centred line below it.
- **Administration API keys.** The admin endpoints under `/api/admin/` sit behind an `X-API-Key`
  header: a ReadOnly key for GET, a ReadWrite key for writes. The mobile endpoints are unchanged and
  still need no key. The Admin site holds the keys server-side and calls the API over `HttpClient`;
  no key ever reaches the browser.
- **Legal document content is one string, not HTML.** *Provisional, needs Graham's nod.* A line
  starting `## ` is a section heading, a blank line separates paragraphs. That maps onto the
  `sections`/`paragraphs` shape `Resources/Raw/data/legal.js` already uses, and means no HTML is
  stored or trusted anywhere. Nothing converts between the two yet: `remote.js` does not fetch legal
  documents, so the app still reads the bundled file.
- **Alert targeting.** `rr_alerts` gained `allVendors`, `vendors`, `expiresAt`, `sendPush`,
  `createdAt` and a four-state `status` (draft, scheduled, published, withdrawn). A document with
  no `allVendors` field predates this and is read as global, which is how every alert behaved
  before. Stored casing is unchanged and must stay: `type` lower-case, `severity` UPPER-CASE (the
  app writes it straight into a class attribute), `status` lower-case. A section's `steps` must be
  absent rather than an empty array: the app branches on its truthiness and `[]` is truthy in JS.
  The app has CSS for CRITICAL, HIGH and MEDIUM only, so LOW and INFORMATIONAL render unstyled
  until two rules are added to the app's CSS.
- **Per-user alert state.** `rr_user_alerts`, one document per user and alert, written only when
  the user acts. Each state is its own nullable timestamp, so one action never resets another.
  Unique index on `userId` + `alertId`.
- **Lesson statuses are not settled.** `CONTENT.md` defines only that `published` shows in the app
  and anything else is hidden, and every document in `rr_insights` is `published`. The dashboard
  counters cover draft, pending, awaitingReview, approved, scheduled and published because Graham
  named those six; nothing in the app or the API treats the middle four differently from draft, and
  no content uses them, so they read zero. *Needs Graham's nod before any of them means anything.*
- **Settings added on request.** Narration (drives a speaker button on the player; no audio exists yet) and
  Sticky diagram (pins the diagram and controls while the text scrolls; default off).
- **Pricing in use (provisional).** EUR 9 a month including 3 vendors, EUR 2 per extra vendor, 3-day free trial,
  billed through Google Play. Sign-in is Google Sign-In only.

## State on 24 December 2026

- The app runs on the Pixel 7 API 36 emulator. If it opens and closes at once, cold boot the emulator.
- The API has run against Atlas and returned OneConnect.
- `TheRoundRobin.Api.Tests` compiles and all 20 pass (run against a local MongoDB, not Atlas).
- Not yet confirmed: the app reading from the API on the emulator, and the status-bar padding fix in
  `MainPage.cs`.
- The Admin has three working modules, all over the API and never straight to Mongo: Vendors (full
  CRUD), Legal Documents (read and update only) and Alerts & News (full CRUD, with vendor
  targeting, scheduling, expiry and withdrawal). Lessons, Content Schedule, Subscribers and
  Settings are still stubs. The dashboard's Lessons panel is real, filtered data from
  `/api/admin/insights` with a counter strip, and shows every lesson by default: a filter applies
  only where a value was supplied, so there is no implicit date restriction. The four top tiles
  and Recently added lessons are still mock.
- `android:usesCleartextTraffic="true"` is on so the emulator can call the local API over HTTP.
  Turn it off once the API is on HTTPS.

## Not built

Real Google Sign-In, Google Play Billing, push notifications, per-user saved and read state on the server,
narration audio, the Cloudflare deployment, privacy policy and terms (the text in the app is placeholder),
a proper mascot (the robin is a code-drawn placeholder).

## Content that needs the owner's technical review

All insight wording is a first draft: OneConnect, virtual server precedence, SNAT Auto Map and
Least Connections. History titles for vendors other than F5 in the bundled sample data are invented filler.
The sample alerts are fictional and carry placeholders in square brackets.

## How he likes to work

Direct, single instructions. No hedging. Fix your own breakage without asking. Say "I don't know" when
that is the case. Check things by running them before saying they work.
