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
| `TheRoundRobin.Mcp` | An MCP server, so a model can author lessons directly. Twelve tools, over the API. |
| `database/` | `seed.js` (sample data) and `seed-templates.js` (the animation templates), both run from mongosh, plus `CONTENT.md` (how to write an insight). |

## Decisions made

- **Insights are data, not markup.** An insight document names a template and supplies its content.
  No HTML, images or video in the database. *Superseded on 27 December 2026 as to where templates
  live: they are in `rr_templates` now, and a new kind of diagram is one insert rather than an app
  update. See the `rr_templates` entry below.*
- **Web app inside the WebView uses classic scripts only.** No ES modules and no fetch of local files,
  because it loads from `file://`. Bundled data files are `.js` that assign to `RR.data.*`.
- **Content source.** `Resources/Raw/js/remote.js` asks the API on start (`RR.config.apiBase`, currently
  `http://10.0.2.2:5080`, the emulator's route to the PC). If the API answers, bundled sample data is
  replaced. If not, the app uses the bundled data. A thin line at the top of the app is green for live,
  grey for sample; Profile shows the reason.
- **Database.** MongoDB Atlas, cluster `cluster0.2qvgspj.mongodb.net`, database `Go2Greece` (shared with
  another product for now, to avoid paying for a second cluster). Every collection is prefixed `rr_`:
  `rr_vendors`, `rr_insights`, `rr_alerts`, `rr_users`, `rr_user_insights`, `rr_devices`,
  `rr_subscriptions`, `rr_payment_events`, `rr_legal_documents`, `rr_templates`. Never touch a collection without the prefix.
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
- **An alert's organisation is its audience.** One control, not two. The Admin offers a single
  Organisation dropdown built from the vendor catalogue, plus `All` as a system option that is not
  a vendor document; it writes `allVendors`, `vendors` and the displayed `organisation` together,
  so the label and the targeting cannot disagree. It is the vendor's **name**, never a product:
  `F5 BIG-IP` as an organisation is the fault this replaced. The free-text box and the separate
  All-vendors checkbox and vendor grid are gone. An alert already targeting several vendors keeps
  a `keep as is` option, because a single-choice control cannot represent it and must not discard
  it. The chosen slug is checked against the catalogue in the controller, not the model: the
  catalogue is not posted with the form.
- **Alert eligibility is applied in the API, not just described.** `GET /api/alerts` takes
  `vendors=f5,cloudflare`, the list the reader follows, and returns only alerts for all vendors or
  naming one of them. Omitting it returns everything, which is what the app did before. Real
  per-user enforcement needs subscriber accounts, which do not exist.
- **The alert projection is an allow-list too**, for the reason the insight one is: `status`,
  `sendPush`, `allVendors` and `vendors` are administration's business and never reach the app.
- **The sample alerts were corrected.** `database/fix-alert-organisations.js`, run from mongosh
  against Atlas: dry run by default, `--eval "APPLY=true"` to write, idempotent, and it touches
  only the six named documents and only while they still hold the wrong value. It fixed
  `F5 BIG-IP` to `F5`, `NETSCALER` to `NetScaler` and `CLOUDFLARE` to `Cloudflare` with the
  matching `vendors`, and made the three news alerts explicitly global. Nobody's feed changed:
  all six already reached everybody because none carried targeting at all. The three news alerts
  keep their organisation (`HMRC`, and two placeholders) because those name the subject of the
  story rather than a vendor, and `All vendors` in that chip would say less. **What the app should
  display as the organisation of a global alert is still open**, and editing one of those three in
  the Admin will overwrite it with `All vendors` until that is decided.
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
- **Lesson statuses: ten, with one state machine and two actors.** Draft, Pending, Generating,
  AwaitingReview, ChangesRequested, Approved, Scheduled, Published, Failed, Withdrawn. Stored
  lower camelCase. `LessonWorkflow.CanMove(from, to, actor)` answers differently for an
  administrator and a generator: a generator may only claim (Pending to Generating) and finish
  (Generating to AwaitingReview or Failed). There is no entry by which a generator reaches
  Approved, Scheduled, Published or Withdrawn, and nothing goes Draft to Published in one step.
  A document with no `status` reads as draft.
- **Claude may never approve, schedule or publish.** Enforced three times over: the MCP server
  offers no such tool, the ContentGeneration key is refused by every `/api/admin` route, and the
  state machine refuses the move whatever the routing. Treat all three as load-bearing.
- **Claude may write a brief and queue it.** `POST /api/content/insights` and the `create_insight`
  tool, so lessons can be started from nothing rather than typed into the Admin first. The
  generator's transitions gained Draft to Pending and nothing else. The brief DTO is deliberately
  narrower than the administrator's: no publication date, no body, no content, no version, so a
  generator describes a lesson and fills it in through the usual claim and submit path, under the
  same template validation. Review and publication stay with a person.
- **A lesson with no animation has no `content` field.** Not BSON null, and above all not the C#
  driver's `{ _csharpnull: true }`, which a `$set` of a null `BsonDocument` writes. That sentinel
  passes an `Exists` check and reaches the app as an object the renderer cannot read, so the
  update builder unsets `content` instead of setting it to null.
- **Claiming is atomic.** `FindOneAndUpdate` matches on the lesson still being Pending, so of two
  generators racing exactly one wins. A claim carries `claimedBy`, `claimedAt` and
  `claimExpiresAt`; a job still Generating past its expiry goes back to Pending, on demand via
  `POST /api/admin/insights/recover-abandoned` and once at API startup.
- **Optimistic concurrency.** Every lesson has an integer `version`, incremented on each write and
  matched in the update filter. A save against a stale version returns 409 rather than overwriting
  someone else's work.
- **The mobile projection is an allow-list, not an exclude-list.** `MongoContentStore` names the
  eleven fields the app reads. This matters: it was an exclude-list naming `content` and `body`,
  which made every new field public by default and leaked `privateInstructions`,
  `revisionInstructions`, `generationError` and `claimedBy` the moment a lesson carried them. A
  field added to `rr_insights` is now private until someone adds it to that list on purpose.
- **Animation content is a `BsonDocument`, not a C# class.** connection-flow wants clients and
  packets, worked-table wants rows and columns; typing it would force the next template to fit one
  of those or need a deployment. It crosses HTTP as `JsonNode`, converted with
  `JsonOutputMode.RelaxedExtendedJson` so numeric precision survives the round trip.
- **Templates live in `rr_templates`, not in the app.** *27 December 2026.* A template is a
  renderer (the JavaScript that draws it), the CSS it needs, a JSON Schema and a list of rules,
  all in one document. Adding a kind of diagram is one insert: no API deployment, no app release.
  This was the whole point, and it is proved by `database/examples/add-template-layer-stack.js`,
  which adds a fifth template that the app and the API have never been compiled with.
  `MongoTemplateSource` caches for 30 seconds, because needing a restart is the same disease as
  needing a deployment, and on a database error it keeps the last known set rather than reporting
  templates as unknown. `database/build-templates.js` regenerates `database/seed-templates.js`
  from the renderers in `Resources/Raw` and the definitions in `database/templates/`; run it after
  changing either. **The app is now running code it downloads, so `apiBase` must be HTTPS before
  it ships.**
- **A lesson arrives with the template that draws it, in one query.** *Graham's call, 27 December
  2026, and it replaced a worse idea of mine.* The first attempt had the app download every
  template at start-up and keep the lot in `localStorage`. That is right for five templates and
  wrong for fifty: measured, fifty would be 523 KB and fifty requests on a cold start, to serve a
  reader who opens one lesson a day and needs exactly one template to draw it. So the mobile
  lesson reads do a `$lookup` from `rr_insights` to `rr_templates` on `template` -> `name`, and
  `GET /api/insights/{slug}` and `/api/insights/today` return a `templateDoc` of `name`, `renderer`
  and `css` beside the lesson. The phone keeps no catalogue, there is nothing to hold in step, and
  a template can never be missing for a lesson that needs it. `templateDoc` was added to the mobile
  allow-list on purpose. The template's `version` is deliberately **not** sent: nothing caches, so
  there is nothing to compare it against, and it would trip the privacy test's search for the
  lesson's own `version`. The schema and rules stay behind; the app validates nothing.
- **The app fetches a lesson when it is opened, not forty at start-up.** `maxFullInsights: 40` is
  gone. Start-up fetches vendors, the headings and alerts; `RR.remote.lesson(slug)` fetches one
  lesson on first ask, installs the renderer that came with it and calls `RR.redraw()`, which is
  deferred a tick so a redraw can never run inside a render. `RR.remote.lessonState(slug)` is what
  the view asks to show `Fetching this lesson...` or the reason it failed. The four templates stay
  bundled in the app, not as a cache but because the bundled **sample** content needs them when
  there is no API at all; that path is tested and still works.
- **Responses are compressed.** `UseResponseCompression`, gzip over HTTPS included. A lesson with
  its renderer is 18 KB raw and 6.5 KB on the wire.
- **Rules are data, in a fixed vocabulary.** Eight kinds, evaluated by `TemplateRuleEngine`:
  `range` (with `maxPath`, so a time can be bounded by the content's own `duration`), `reference`
  (allowed literals plus ids gathered from one or more `fromPath`s), `compare` (two fields of the
  same object), `ascending`, `startsAt`, `noOverlap`, `countWhere` (with `exactly`, `min` or `max`)
  and `sameLength`. A path uses `[]` to fan out across an array, so a problem comes back at
  `content.packets[3].start`, which is where the author can see it. Prose in a `message` is for the
  author; it is published as `x-rules` beside the schema, exactly as before.
- **Templates own their own rules.** `ITemplateSchema` per template, derived by reading the
  renderer the app actually runs, publishing JSON Schema plus `x-rules` for what a schema cannot
  express. Content that satisfies the renderer is the only definition of valid, so the tests assert
  the existing lessons pass. They catch the three faults that break an animation silently rather
  than loudly: a packet naming no such client, a packet whose start equals its end (the renderer
  divides by zero), and `parts` not ascending from zero.
- **A lesson's slug is a rule, in `LessonSlug`.** *27 December 2026.* `LessonSlug.From(wanted,
  vendor, title)` is the one place it is decided, and `lesson-editor.js` does the same two steps in
  the browser so the box shows what will be stored. Two faults were fixed, both found by comparing
  the two sides rather than by anything failing. **One:** the API tested `char.IsLetterOrDigit`,
  true of every Unicode letter, so `Café networking` became `café-networking` - which fails the
  Editor's own `^[a-z0-9]+(-[a-z0-9]+)*$` and could therefore never be typed, but reached the
  database anyway through a brief posted with no slug, and from there into a URL. Accents are now
  folded rather than dropped, so it gives `cafe` and not `caf`. **Two:** the Editor prefixed the
  vendor and the API did not, so the same lesson was `f5-understanding-oneconnect` from the Admin
  and `understanding-oneconnect` from the MCP. **Every slug starts with its vendor now**, enforced
  in `LessonSlug` rather than only in the browser, because a slug can also arrive from the
  administration API. All four published slugs already satisfied both rules and are unchanged; a
  test asserts they survive the rule untouched, because a change here would rename a published
  lesson and orphan it in the app. **Changing a lesson's vendor does not re-slug it**, deliberately
  and for that same reason, so an F5 lesson moved to NetScaler keeps its `f5-` prefix until someone
  edits the slug by hand.
- **`durationLabel` is derived**, never typed: `"{durationSeconds} sec"`, recomputed on every write.
- **The Admin's preview is the app.** An MSBuild target copies `core.js`, every template, `app.css`
  and the Fira fonts from `TheRoundRobin/Resources/Raw` into `TheRoundRobin.Admin/wwwroot/preview/app/`
  at build time. Those copies are git-ignored; the MAUI project is the single source of truth, so
  change a template there and the next Admin build picks it up. It runs in an iframe because
  `app.css` styles bare elements and would otherwise repaint the administration page. The frame
  takes the editor's current values over `postMessage`, so unsaved work plays.
- **Lesson statuses are not settled.** `CONTENT.md` defines only that `published` shows in the app
  and anything else is hidden, and every document in `rr_insights` is `published`. The dashboard
  counters cover draft, pending, awaitingReview, approved, scheduled and published because Graham
  named those six; nothing in the app or the API treats the middle four differently from draft, and
  no content uses them, so they read zero. *Needs Graham's nod before any of them means anything.*
  The ten statuses above are now implemented end to end, but only `published` is what the app reads.
- **Administration settings live in `rr_settings`.** One document, `key: "administration"`,
  holding `lessonsPageSize`, `scheduledLessonsCriticalThreshold` and
  `scheduledLessonsWarningThreshold`. There is no create step: the first save upserts on the key,
  so there is never a second document. A read with nothing stored returns the defaults (20, 10,
  50) rather than nothing, and says `stored: false`, so every caller has usable values from the
  first run. The defaults are named once in `SettingsDocument.Defaults` and mirrored in the
  Admin's own model, which is what Restore defaults fills in. `GET`/`PUT /api/admin/settings`,
  behind the usual keys; validation (page size 1-200, warning above critical) runs on the server
  as well as in the browser. Both settings are read per request, so a change takes effect on the
  next page load with nothing restarted.
- **Settings added on request.** Narration (drives a speaker button on the player; no audio exists yet) and
  Sticky diagram (pins the diagram and controls while the text scrolls; default off).
- **Pricing in use (provisional).** EUR 9 a month including 3 vendors, EUR 2 per extra vendor, 3-day free trial,
  billed through Google Play. Sign-in is Google Sign-In only.

## The platform: four products, one backend

*Agreed with Graham on 29 December 2026. Only the catalogues are built; everything else here is
a decision, not code.*

The Round Robin is the first of four branded applications over one API, one database, one Admin,
one MCP and one lesson production engine:

| Product | Subject |
|---|---|
| The Round Robin | ADC and application delivery |
| Application Security | OWASP, API security, application security generally |
| The Daily WAF | vendor-specific WAF knowledge |
| Study Guides | certification preparation, F5 first |

- **A product is a tag on a lesson, not a tenant.** `Mongo:CollectionPrefix` is deliberately not
  used to separate them. Four prefixes would mean four databases and a lesson could not be shared
  between products, which is the one thing this design exists to allow.
- **Products and roles are explicit targeting metadata.** A lesson carries `products` and `roles`,
  both arrays of slugs, both optional. No `products` reads as The Round Robin; no `roles` reads as
  every role. That is how every lesson written before this stays correct without being touched, and
  it is the rule `rr_alerts` already uses, where an absent `allVendors` reads as global.
- **Assignment is deliberate, never inferred.** Nothing derives a product or a role from a lesson's
  text, vendor or template. An ADC lesson that mentions a WAF is not a Daily WAF lesson.
- **No inheritance and no content variations.** Where a subject needs different treatment for an
  engineer, an architect, a CISO or a project manager, that is a separate lesson carrying that role.
  There is no base lesson, no override, no generated variant. A role decides who is shown a lesson,
  never what it says.
- **Both catalogues are data.** `rr_products` and `rr_roles` are collections, edited in the Admin
  like vendors. Four of each today; a fifth is a row, not a deployment. Slugs are checked in the
  controller against the catalogue, as an alert's vendor slug already is, because the catalogue is
  not posted with the form.
- **Targeting stays on the server.** `products` and `roles` are not added to `PublicInsightFields`.
  The API decides what an app is sent; the app is never told why. The mobile projection remains an
  allow-list.
- **An app names its own product, and silence means The Round Robin.** A request carrying no product
  behaves exactly as today, so every installed copy keeps working and the change can ship before any
  second app exists.
- **Four apps, one codebase.** One MAUI project, four build configurations, four package
  identifiers, differing by a product key in `RR.config` and a theme stylesheet. Separate projects
  would fork `Resources/Raw` and leave four copies of the player to maintain.
- **Templates are product-agnostic and unchanged.** `rr_templates`, the `$lookup`, the renderers,
  the schema and the rule engine know nothing of products or roles and need not.

### Study Guides is a sibling, not a fourth skin

A customer picks a vendor and then a certification, so the hierarchy is vendor, certification level,
certification or exam, blueprint version, blueprint section, blueprint objective, lessons. It shares
the templates, the Admin, the MCP and the production engine, and not the daily-feed app. It is not
being built yet. It is recorded now so the other three do not introduce constraints that block it:

- **The blueprint mapping is its own collection, never fields on a lesson.** The relationship is
  many-to-many both ways: an objective needs several lessons, and a lesson serves objectives in more
  than one exam, since 301A and 302 overlap heavily. `exam` and `objective` as fields on
  `rr_insights` would silently declare one lesson, one objective, and undoing that later is a
  migration. `rr_insights` keeps the shape all four products share.
- **Blueprint version is an axis, not a label.** When a blueprint is reissued the lessons do not
  change, their mapping does. A join keyed on an objective within a blueprint version can be
  re-mapped with the old version left intact for anyone mid-study.
- **`publishDate` stays optional and `today` stays The Round Robin's rule.** A Study Guides lesson
  is not dated, it sits in a syllabus. Nothing in the Admin, the MCP or the workflow may start
  requiring a publication date, and `/api/insights/today` stays a Round Robin endpoint rather than
  becoming the general way to fetch a lesson.
- **Progress tracking follows `rr_user_alerts`.** One document per user per objective, each state
  its own nullable timestamp, unique index on the pair. It needs subscriber accounts, which do not
  exist.
- **Certification level is per-vendor vocabulary** - Administrator, Specialist, Expert for F5,
  Associate and Expert elsewhere - so it is data in a collection, never an enum in C#.

### Still open

Whether a reader's chosen roles filter their feed, and where that preference lives: the user
document is the obvious place, but no subscriber accounts exist, so nothing can enforce it. Whether
`rr_vendors` gains a `products` array, which it must, because Microsoft Azure belongs to Study
Guides' vendor list and not to this one's. The whole of the Study Guides data model.

## The editorial workflow

```
  Draft ──submit──▶ Pending ──claim──▶ Generating ──submit──▶ AwaitingReview
                       ▲                    │                       │
                       │                    └──fail──▶ Failed       ├──approve──▶ Approved ──▶ Scheduled ──▶ Published
                       │                                  │         │                                  ▲        │
                       └──retry───────────────────────────┘         └──request-changes──▶ ChangesRequested      │
                                                                                                │               │
                                                                                                └──submit───────┘
                                                                                      Published ──withdraw──▶ Withdrawn
```

An administrator drives everything except claim, generator-submit and fail, which only a
ContentGeneration credential can do. Any status can return to Draft, which releases the claim.

## The endpoints

**Administration, `/api/admin/insights`** — `X-API-Key`, ReadOnly for GET, ReadWrite for writes.

| Route | What it does |
|---|---|
| `GET /` | A page of lessons. Every filter optional: vendor, product, status, date, search, sort, descending, page, pageSize. Returns items, total and the counts over everything matched. |
| `GET /statuses`, `GET /templates` | The pickers. |
| `GET /templates/{name}/schema` | JSON Schema plus the renderer's own rules. |
| `POST /validate` | Checks content against a template without saving. |
| `GET /{id}`, `POST /`, `PUT /{id}`, `DELETE /{id}` | The lesson. Delete only while Draft. |
| `GET /{id}/revisions`, `GET /revisions/{revisionId}` | The history. |
| `POST /{id}/duplicate` | A Draft copy. |
| `POST /{id}/{submit\|approve\|request-changes\|schedule\|publish\|withdraw\|retry\|revert-to-draft}` | The workflow moves. |
| `POST /recover-abandoned` | Lapsed claims back to Pending. |

**Content generation, `/api/content`** — the ContentGeneration key only; administration keys are
refused. `vendors`, `pending`, `revisions`, `insights/{id}`, `templates`,
`templates/{name}/schema`, `templates/{name}/example`, `validate`, `insights/{id}/claim`,
`insights/{id}/submit`, `insights/{id}/fail`. There is deliberately no route that publishes,
approves, schedules, withdraws or deletes.

**Mobile** — unchanged, still needs no key.

## The MCP server

Twelve tools: `create_insight`, `list_vendors`, `list_pending_insights`,
`list_revision_requests`, `get_insight`, `claim_insight`, `list_templates`,
`get_template_schema`, `get_example_insight`, `validate_content`, `submit_insight`,
`report_failure`.

`create_insight` is the point of the server: a brief in, a finished lesson awaiting review out,
without anything being typed into the Admin first. Call it once per lesson to start a batch, for
example ten on one vendor. It writes the lesson as Draft and queues it (Pending), and that is as
far as it goes.

It reaches the API over HTTP and never opens a database connection, so the state machine, the
atomic claim and template validation all still apply. Configuration is two environment variables,
`RoundRobin__ApiBase` and `RoundRobin__ContentKey`; registration and an end-to-end test are in
`TheRoundRobin.Mcp/README.md`. The key is `ApiKeys:ContentGeneration` on the API, in user secrets.

## State on 26 December 2026

- The app runs on the Pixel 7 API 36 emulator. If it opens and closes at once, cold boot the emulator.
- The API has run against Atlas and returned OneConnect.
- `TheRoundRobin.Api.Tests`: 88 pass against a local MongoDB, not Atlas.
- Not yet confirmed: the app reading from the API on the emulator, and the status-bar padding fix in
  `MainPage.cs`.
- The Admin has five working modules, all over the API and never straight to Mongo: Vendors (full
  CRUD), Legal Documents (read and update only), Alerts & News (full CRUD, with vendor targeting,
  scheduling, expiry and withdrawal) Lessons (the list, a five-tab editor and every workflow
  move) and Settings (pagination and the content-availability thresholds, with a live preview).
  Content Schedule and Subscribers are still stubs.
- The dashboard is real throughout but one tile. Active vendors, Published lessons, Scheduled
  lessons and Recently added lessons all come from the API; Active subscribers shows an em dash
  and says subscriber accounts are not built, because nothing produces that figure. The Lessons
  panel shows every lesson by default: a filter applies only where a value was supplied, so there
  is no implicit date restriction. `MockDashboard.cs` is deleted.
- `android:usesCleartextTraffic="true"` is on so the emulator can call the local API over HTTP.
  Turn it off once the API is on HTTPS.

## Not built

Real Google Sign-In, Google Play Billing, push notifications, per-user saved and read state on the server,
narration audio, the Cloudflare deployment, privacy policy and terms (the text in the app is placeholder),
a proper mascot (the robin is a code-drawn placeholder). No subscriber accounts exist, so the
dashboard's subscriber tile has nothing to show. Content Schedule and Subscribers in the
Admin are still stubs. Voiceover generation was explicitly out of scope and is not started.

## Content that needs the owner's technical review

All insight wording is a first draft: OneConnect, virtual server precedence, SNAT Auto Map and
Least Connections. History titles for vendors other than F5 in the bundled sample data are invented filler.
The sample alerts are fictional and carry placeholders in square brackets.

## What is open

`TODO.md` is the list, with what each item is blocked on. It is the one place to look before
starting work; this file records what was decided, not what is left.

## How he likes to work

Direct, single instructions. No hedging. Fix your own breakage without asking. Say "I don't know" when
that is the case. Check things by running them before saying they work.
