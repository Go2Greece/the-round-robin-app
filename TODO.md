# The Round Robin: what is open

The backlog. `CLAUDE.md` records what was decided and what exists; this records what is left and
what each thing is waiting on. Written 26 December 2026.

**Everything on this list is version 1.** Graham's call, 26 December 2026: there is no "after
version 1" pile. The order below is by what each item is waiting on, not by priority.

Three of them gate most of the others and are worth doing early. **Subscriber accounts** block the
dashboard's subscriber tile, real per-user alert eligibility, per-user saved and read state, the
job title question and billing. **The Cloudflare deployment** blocks everything being real:
nothing is hosted, and the app currently talks to a PC. **The privacy policy and terms** block
listing on Google Play and block collecting email addresses on the website, since there is nothing
to point a consent notice at.

The application builds, 88 tests pass, and every module in the Admin that is not listed as a stub
works end to end.

---

## Waiting on Graham, not on work

These are decisions. None of them can be made by guessing, and each one blocks something real.

- [ ] **Run the alert correction against Atlas.**
      `mongosh "<connection string>" database/fix-alert-organisations.js` for the dry run, then the
      same with `--eval "APPLY=true"`. Fixes `F5 BIG-IP` to `F5`, `NETSCALER` to `NetScaler`,
      `CLOUDFLARE` to `Cloudflare`, and makes all six alerts explicit about who they reach.
      Nobody's feed changes. Tested against a copy; idempotent.

- [ ] **What the app shows as the organisation of a global alert.**
      Three sample alerts name the subject of a news story (`HMRC`, and two placeholders) rather
      than a vendor. The Admin now derives the chip from the audience, so editing one of those
      three overwrites it with `All vendors`, which says less. Options: accept that, add a separate
      optional subject field for news, or hide the chip when an alert is global. Until this is
      settled, do not edit those three in the Admin.

- [ ] **What the six middle lesson statuses mean.**
      Draft, Pending, Generating, AwaitingReview, ChangesRequested, Approved, Scheduled, Failed and
      Withdrawn are implemented end to end, but only `published` is what the app reads, and nothing
      treats the middle four differently from draft. The dashboard counts them because they were
      named; they read zero. Needs a nod before any of them means anything.

- [ ] **Whether legal document content stays one string.**
      Provisional. A line starting `## ` is a heading, a blank line separates paragraphs, which maps
      onto the shape `Resources/Raw/data/legal.js` already uses. Nothing converts between the two
      yet and `remote.js` does not fetch legal documents, so the app still reads the bundled file.

- [ ] **Check whether `rr_legal_documents` has anything in it on Atlas.**
      It was empty in the local copy. I cannot reach Atlas: the MongoDB connector is disabled for
      the organisation.
      `db.rr_legal_documents.find({}, {slug: 1, title: 1, version: 1})`

---

## Job title at registration, to pitch content at the right level

Asked once at registration and stored on the user. Four to begin with, in Graham's words:

| Value | Who |
|---|---|
| `engineer` | What every lesson is written for today |
| `ciso` | Chief Information Security Officer |
| `recruitment-consultant` | |
| `project-manager` | |

The point is the pitch, not the subject: the same topic aimed at the right technical or knowledge
level. A CISO wants what a vulnerability costs and who has to act; an engineer wants the mechanism;
a recruitment consultant wants the vocabulary well enough to talk to candidates.

**The screen flow exists; the backend does not.** The app already has the journey: Welcome,
`Continue with Google`, then `Choose your vendors` and `Start my 3-day free trial`. A job title
step belongs in that flow, next to the vendor choice, and the screen is a morning's work.

What is missing is underneath it. `Continue with Google` sets `signedIn = true` in local state and
navigates; it talks to nothing. `remote.js` only reads. The API is read-only and has no route that
writes a user, and nothing creates an `rr_users` document, so today there is nowhere to put the
answer and nothing to read it back from. Preferences live inside the user document, so the field
belongs there alongside the vendor selection once that document is being written.

So this splits in two, and the first half can be built without the second: ask the question and
hold the answer in the same local state the vendor selection already uses, and persist it when
accounts arrive.

Where it goes, when the time comes: `V.subscribe` in `views.js`, as a band above
`Choose your vendors`. A radio group rather than the vendor grid's toggles, since exactly one
applies. `RR.state` gains `role`, the trial button stays disabled until one is picked, and
`signout` clears it. Store the id, never the label, so the wording can change without touching
anybody's stored answer. Four ids: `engineer`, `ciso`, `recruitment-consultant`,
`project-manager`. A morning's work.

**One decision has to come first, because everything else follows from it.** How does a job title
change what somebody reads?

1. **One lesson, several versions of its words.** `body` and the captions become per-role, the
   animation stays shared. One subject, four pitches, authored together. Costs a schema change to
   `rr_insights`, a bigger editor, and four times the writing per lesson.
2. **Separate lessons, each tagged with the roles it suits.** No schema change beyond a `roles`
   array and a filter on the daily pick. Simplest to build, but a lesson written for an engineer is
   simply withheld from a CISO rather than rewritten for them, so some days a role gets nothing.
3. **One lesson, one pitch, the role only choosing which lessons you are shown.** Cheapest of all,
   and closest to what exists: the daily pick already filters by vendor, and role becomes a second
   axis on the same mechanism.

I have not chosen. (2) and (3) are a day's work; (1) is a rewrite of how a lesson is stored,
authored, validated and previewed, and would change the MCP brief as well, since a generator would
have to be told which role it is writing for.

Also undecided:

- [ ] Can somebody change their job title later, or is it fixed at registration?
- [ ] Are these four the final list, or the first four? Adding a fifth is cheap under (2) and (3)
      and expensive under (1).
- [ ] Does the role affect the animation, or only the words around it?
- [ ] What happens to the 6 lessons that already exist, all written for an engineer?

---

## Collect email addresses on the website

A form on `TheRoundRobin.Web`, the promotional site, taking a name and an email address, stored so
they can be emailed later. Probably through HubSpot or something like it, though that is not
settled.

**The website currently talks to nothing.** One page, no form, no `HttpClient`, no database: it
serves static markup and that is all. So this is not a form added to an existing pipe, it is the
first one.

**There is nowhere to put the addresses.** No collection holds them. Following the convention,
something like `rr_leads` or `rr_signups`, prefixed `rr_` like everything else in the shared
`Go2Greece` database.

**And nothing can write it yet.** The API is read-only. Every write that exists is behind an
administration key or the generation key, and this would be the first write from a caller who is
anonymous and on the public internet. That is the part to think about rather than the form.

Decisions, none of them made:

- [ ] **How the website reaches the database.** The Admin's rule is that it never opens a Mongo
      connection and goes through the API instead; the same rule would put a new public endpoint on
      the API. Worth keeping, but it means a public write route on a service that currently has
      none.
- [ ] **What stops it being filled with rubbish.** An unauthenticated public write invites bots.
      Rate limiting, a honeypot field, a captcha, or accepting the noise and cleaning it later.
- [ ] **Whether the addresses live in Mongo at all, or go straight to HubSpot.** If HubSpot is
      going to be the list, a copy in `rr_leads` is either a useful record or two places to keep in
      step. Decide which before building both.
- [ ] **What they are consenting to**, in words on the form. These are real people's email
      addresses collected for marketing, which needs consent wording and a privacy policy to point
      at. The privacy policy is still placeholder text, which is listed above.
- [ ] **What the form collects.** Name and email were named. Anything else (job title, which would
      line up with the registration question above) is a separate decision.

---

## Templates move into the database

Graham's call, 26 December 2026, after an evening spent drawing two new templates by hand:
**templates are going into a new collection, so a new kind of diagram no longer means an app
release.** The reasoning is what the evening demonstrated rather than anything theoretical. Nobody
could predict the DNS layout until it was drawn and looked at, so building templates up front would
mostly be guesswork; they have to be added one at a time, when a real lesson asks for one.

Today a template is a JavaScript file in `TheRoundRobin/Resources/Raw/js/templates/` plus its rules
compiled into the API as an `ITemplateSchema`. There are now four: `connection-flow`,
`worked-table`, `sequence-ladder` and `hub-and-spokes`. Each is 3 to 9 KB, so fifty would be about
a third of a megabyte, which is nothing. **Size was never the problem. The app release is.**

- [x] **A new collection for templates, `rr_templates`.** Done, 27 December 2026.
      One document per template holding the renderer, its styling, a JSON Schema and its rules as
      data. `ConnectionFlowSchema.cs` and `WorkedTableSchema.cs` are deleted; `MongoTemplateSource`
      reads the collection and caches for 30 seconds, `TemplateRuleEngine` evaluates the rules, and
      `TemplateRegistry` keeps the surface it had, so no controller changed. The API, the MCP's
      `get_template_schema` and the Admin preview all read that one document.
      **Proved**: `database/examples/add-template-layer-stack.js` adds a fifth template as nothing
      but an insert, and it validated and rendered with nothing rebuilt or restarted.

- [x] **~~The app downloads templates and caches them.~~ Superseded the same day.**
      Built, then thrown away on Graham's call, and he was right. Downloading the whole catalogue
      is right for five templates and wrong for fifty: 523 KB and fifty requests on a cold start,
      for a reader who opens one lesson a day. `js/templates-remote.js` and the `localStorage`
      cache are deleted. The lesson now carries its own renderer - see below.

- [x] **A lesson arrives with its template, in one query.** Done, 27 December 2026.
      `$lookup` from `rr_insights` to `rr_templates`, so `GET /api/insights/{slug}` returns the
      renderer and CSS beside the lesson. The app fetches a lesson when it is opened rather than
      forty at start-up, installs the renderer that came with it, and keeps no catalogue.
      **Proved**: a lesson using `layer-stack` - a template with no file in the app at all - was
      opened and drawn, with nothing rebuilt.

- [ ] **HTTPS, before this ships.** `apiBase` is `http://10.0.2.2:5080` and
      `usesCleartextTraffic` is on. That was tolerable when the API sent text. It now sends
      JavaScript the app executes, so on plain HTTP anyone between the phone and the API can
      replace a renderer with their own code. This is the one blocking item of the whole change.

- [ ] **An Admin page to add and manage templates.**
      Graham asked for one. Today a template is added with mongosh. The page needs: the list with
      versions, a new-template form (name, summary, renderer, CSS, schema, rules), the preview
      running the candidate before it is saved, and publish/withdraw via `status`. The rule
      vocabulary the engine understands is range, reference, compare, ascending, startsAt,
      noOverlap, countWhere and sameLength - the page should offer those rather than free JSON.

- [ ] **Versioning when a renderer changes under existing lessons.**
      A template is upserted on its name, so editing one changes how every lesson already using it
      draws. `version` exists and the app re-downloads on a bump, but nothing checks that old
      content still satisfies a changed schema. At minimum, saving a template should validate every
      lesson using it and refuse, or warn, if any would break.

- [ ] **Lock down who can write `rr_templates`.**
      Whoever can write to it can run code on every phone. This is the real cost of the approach and
      needs deciding deliberately, not inherited from how the other collections are protected.

- [ ] **Host the API, then expose the MCP as a remote connector.**
      Needed for the next item and blocked by the Cloudflare deployment. Nothing can be browser-side
      while the API lives on a PC.

- [ ] **Let a browser-side Claude read the template list and push a design.**
      Graham's point, made several times before it landed: a layout is fixed by eye, in visual
      back-and-forth, and correcting a drawing blind through code means each fix can quietly break
      something else. Once the API is hosted and the MCP is a remote connector, Claude Design can
      call it for the templates that exist and their rules, the look gets settled where it can be
      seen, and only then does it become a template.

- [ ] **Write the design system for templates - not for lessons.**
      Offered twice this evening and never added, so here it is. For *writing a lesson* no design
      system is wanted: the schema is derived from the renderer and a second prose description of
      the same rules would drift. For *drawing a new template* there is nothing written down at
      all. The palette, type scale, stroke weights, box language, the 378-wide stage and the motion
      grammar - how a box appears, how a packet travels, how a caption times - live implicitly in
      `app.css` and the four template files, so anyone building a fifth has to reverse-engineer the
      look by reading `connection-flow.js`. Tonight proved the cost: `sequence-ladder` and
      `hub-and-spokes` only match the other two because they were copied from them by hand.
      This is also the thing a browser-side Claude needs in order to design a template that belongs,
      so it pairs with the connector item above.

- [ ] **Known fault in `hub-and-spokes`: the last round of fixes dropped arrows that were there
      before.** Recorded, not fixed - Graham stopped the work deliberately rather than have it
      patched blind again. The arrowheads on completed wires are not all drawn after the badge
      z-index and perpendicular-offset changes. Fix this *after* the layout is settled visually,
      not before.

---

## The full article on the website, behind a signed link from the app

Graham's call, late on 26 December 2026. A lesson in the app gets a link to a fuller write-up on
the website. **That page must not be public**, or there is no reason to buy the app. So the app
passes the user's session across in the query string, not in the clear, and the website decodes it,
checks the user table for a live session, and only then shows the article. His words: "effectively
behaving like a SAML, but not exactly."

Deliberately not designed tonight. What follows is only what has to be true before it can be.

- [ ] **There is no session ID yet.** This is the thing to settle first, and it is easy to assume
      away. Sign-in today is local only: `signin` sets `s.signedIn = true` in the app and nothing
      else happens. `remote.js` only reads, the API has no user-write route, and nothing writes to
      `rr_users`. So there is no session anywhere, in the database or otherwise, for a link to
      carry. **Blocked by subscriber accounts**, as most things are.

- [ ] **Decide what actually crosses in the query string.** Worth saying once, because "salt it"
      is not quite enough on its own: a salted value is still a fixed string, so whoever is sent
      the link gets the article too, forever. What is wanted is a short-lived signed token - who it
      is for, which article, when it expires, signed with a key only the API and the website hold.
      That is a token, not an encrypted session ID, and it is a different thing to build. Not a
      decision to make at midnight.

- [ ] **The article pages themselves.** `TheRoundRobin.Web` is one promotional page today. Where
      the long-form articles live, whether they are their own collection or the existing lesson
      `body` expanded, and who writes them, are all open.

- [ ] **Confirm the domain.** Spoken as "proxy.eu" on the call, which is probably APPROXEE's own
      domain misheard. Not guessed at here.

---

## Content, needing technical review

- [ ] **Every insight is a first draft.** OneConnect, virtual server precedence, SNAT Auto Map and
      Least Connections. None has been checked by someone who knows it is right.
- [ ] **History titles for vendors other than F5 are invented filler** in the bundled sample data.
- [ ] **The sample alerts are fictional** and carry placeholders in square brackets.

---

## Small and self-contained

Each of these is an hour or less and needs nobody's permission.

- [ ] **`.vs/slnx.sqlite` is tracked in git.** A Visual Studio scratch file that should not be.
      `git rm --cached .vs/slnx.sqlite` and add `.vs/` to `.gitignore`.
- [ ] **The app has no CSS for LOW and INFORMATIONAL alert severities.** Only CRITICAL, HIGH and
      MEDIUM. The other two render unstyled until two rules are added to `app.css`.
- [ ] **Confirm the app reads from the API on the emulator.** Never verified.
- [ ] **Confirm the status-bar padding fix in `MainPage.cs`.** Never verified.
- [ ] **Turn off `android:usesCleartextTraffic`** once the API is on HTTPS. It is on so the
      emulator can reach the local API over HTTP.

---

## Not built at all

Bigger pieces. Each is a project rather than a task.

- [ ] **Content Schedule** in the Admin — still a stub.
- [ ] **Subscribers** in the Admin — still a stub, and nothing produces a subscriber figure, which
      is why the dashboard tile shows an em dash.
- [ ] **Subscriber accounts.** Blocks the dashboard tile, real per-user alert eligibility, and
      per-user saved and read state on the server.
- [ ] **Real Google Sign-In.**
- [ ] **Google Play Billing.**
- [ ] **Push notifications.** The alert targeting is ready for it; the delivery is not built.
- [ ] **Narration audio.** The setting and the speaker button exist; no audio does.
      Voiceover generation was explicitly out of scope.
- [ ] **The Cloudflare deployment.** No Dockerfile, no Worker.
- [ ] **A privacy policy and terms.** The text in the app is placeholder.
- [ ] **A proper mascot.** The robin is a code-drawn placeholder.

## Rich text in the lesson body

*Asked for on 27 December 2026.* Graham wants to bold, italicise and colour words in the
paragraphs under the diagram on the mobile screen.

Today `body` is an array of plain strings and the app writes each one into the DOM as text, so
there is no markup and nothing to style. Storing HTML is the wrong answer for the same reason
templates do not ship HTML: it would have to be trusted, and it reaches the phone.

Blocked on Graham's call on two things:
- **How far the formatting goes.** Bold and italic are easy. Colour is the question: a free
  choice of any colour will not survive dark mode and will not match the palette, so the
  likely answer is a small fixed set of named roles (say `warn`, `key`, `muted`) that map onto
  the palette and have a dark-mode value each.
- **How the author types it.** A convention in the string (`**bold**`, `_italic_`, something
  like `[key]word[/key]`) parsed by the app, or structured runs in the document. The first is
  easier to type in the Admin and easier for the MCP to produce; the second is unambiguous.

Whichever is chosen it needs: a parser in the app's renderer that emits elements rather than
HTML, CSS for the roles in both modes, an editor control in the Lesson Editor, and the same
vocabulary published to the MCP so a generated lesson can use it.

## The login lockout message is a query string, not state

`AccountController.Login` shows "Too many attempts. Try again in about N minutes." when the URL
carries `?tooMany=1&retryAfter=N`. Anyone can type that, and a URL kept in the address bar goes on
showing it after the lockout has expired, which is how it wasted twenty minutes on 28 December
2026: the page said he was locked out when he was not, so he stopped trying.

The throttle itself is real, in `AdminPasswordService`: five failures from one address inside five
minutes. Only the message is in the wrong place.

**What it should do.** The POST should answer from the throttle's own state, and a GET should ask
the throttle whether this address is locked out rather than believe the URL. Then the message
cannot be faked, cannot linger, and tells the truth about the time remaining.

Blocked on nothing. It is small, and it is worth doing before anyone else uses the Admin.

## Tomorrow: the app on the phone, with Graham's voice

Graham's goal, in his words: get it on his phone to see what it looks like, with narration that is
a nice human voice and his own. A thousand subscribers in six months.

**Two clicks first**, both in the Admin's new Templates page:

1. Publish `state-timeline`. It is in Atlas as a draft.
2. Withdraw `monitor-state`. Same template under its old, too-specific name. Withdraw rather than
   delete, because nothing deletes a template: a lesson naming one must always find it.

Then Request changes on `f5-how-a-health-monitor-marks-a-pool-member-down`, which is Awaiting
Review. That puts it in `list_revision_requests`, which is the only way Claude can touch it. Move
it to `state-timeline`, rewrite the body for a state diagram rather than a ladder, and fix the
fault Graham spotted: Member 3 is probed and never answers, so it reads as a second failure.

### The voiceover, settled in principle and not built

**Two clocks, and neither can be the other.** The narration of this lesson runs about 24 seconds.
The diagram's timeline is 80 seconds of *monitored* time: 5-second probe intervals, a 16-second
timeout. Stretch the diagram to the voice and the timeout becomes 4.7 seconds; stretch the voice
to the diagram and nobody can speak that slowly. So the audio is the clock in wall time, and a
handful of anchors map it onto diagram time:

```
voice  0.0s -> diagram  0s
voice  5.7s -> diagram 33s
voice 11.6s -> diagram 49s
voice 18.9s -> diagram 63s
voice 23.8s -> diagram 80s
```

Between anchors it interpolates. The payoff is that dwelling on a point holds the diagram there:
he is not reading to a stopwatch. Proved in a prototype (audio element as the clock, scrubbing
included, no page errors); not in the app.

**What is built:** nothing in the product. `prefs.narration` toggles a speaker button that plays
nothing. `RR.Player` counts frames with `requestAnimationFrame`, so `t` has to come from
`audio.currentTime` instead, or the two drift within seconds.

**What is still open:**
- Where the anchors come from. Transcription gives word timings; if the captions are read as the
  script the match is automatic, and if he talks freely someone marks them. Not decided.
- Storage. R2 and a URL on the lesson is most of it. No bucket, no field, no upload page.
- `durationSeconds` is typed today and the audio should supply the wall duration. The diagram
  timeline stays authored, because it is monitored time.

### Before it can go on the phone

- `RR.config.apiBase` is still `http://10.0.2.2:5080`. It has to be the Cloudflare HTTPS address.
- `android:usesCleartextTraffic="true"` comes off at the same time.
- Both matter more than usual now: the app downloads and executes template JavaScript.

### Worth keeping

`GET /__build` on any of the four Workers says which build is actually *running*, which is a
different question from which is deployed. Two days went mostly on not being able to ask it.

## Voiceover: the mechanism is built and proved (28 December 2026)

`RR.Player` takes an optional `narration: { url, anchors }`. With it, the recording is the
clock: `t` is read from `audio.currentTime` rather than counted from `requestAnimationFrame`,
and the diagram is told where it should be by mapping that time through the anchors. Without
it, nothing changes - the player runs on its own clock exactly as before.

**Anchors** are `[{ audio, animation }]`: pairs of seconds pinning a moment in the recording to
a moment in the diagram. Between two anchors the mapping is a straight line; past the last one
it carries on at the same rate so a recording that overruns does not freeze the picture. Both
ends are pinned, so a recording can never map off the end of the diagram.

Why not simply stretch one to fit the other: speeding a voice up makes it sound wrong, and
stretching the animation makes the numbers it teaches a lie - a 16 second timeout has to be 16
seconds. Two clocks, pinned at named moments, is the only honest answer.

Proved with a stand-in recording (espeak, 27.7s) against an 80s diagram:

```
  voice      0s  ->  diagram   0.0s   <- anchor
  voice      3s  ->  diagram  17.9s
  voice   5.53s  ->  diagram  33.0s   <- anchor
  voice      9s  ->  diagram  40.5s
  voice  12.91s  ->  diagram  49.0s   <- anchor
  voice     17s  ->  diagram  56.1s
  voice  20.94s  ->  diagram  63.0s   <- anchor
```

`docs/narration-proof.png` is the diagram at voice 14s: Member 2 down, the timeout bar full,
and the caption saying what the voice is saying at that second.

**Learned the hard way, and it matters for hosting:** the browser reports no seekable range
unless the server answers HTTP Range requests, and `currentTime` then silently will not move.
Whatever serves the audio (R2 behind a Worker) must support Range, or the scrub bar will not
work on a phone.

### What is still open

- **A lesson carries no narration yet.** `rr_insights` needs an audio URL and the anchor list,
  the mobile projection needs them added to the allow-list on purpose, and `views.js` needs to
  pass them to the player. Deliberately not guessed at: where the file lives (R2) and how it is
  uploaded are Graham's calls.
- **Where the anchors come from.** If Graham reads the captions as script, word timings from a
  transcription give them automatically. If he talks freely, he marks them by hand - which
  argues for a small page in the Admin that plays the recording beside the diagram and records
  a mark on a keypress.
- **Nothing records or uploads audio yet.** `/tmp/claude-0/s/630917284635/scratchpad/talk-over-me.mp4`
  is the silent prompter to talk over; it is a scratch file and will not survive.

## monitor-state: the schema does not require what the renderer needs (29 December 2026)

A member's DOWN period comes from an explicit `down: [{from, to}]` array. The renderer does
not derive it from the probes, and the schema does not require it, so content with a member
that misses every probe validates cleanly and then animates as permanently UP. That is the
quiet kind of wrong: nothing fails, the diagram is just silently a lie.

Either the renderer should derive the state from the probes and the timeout, which is what a
reader would expect from a template whose whole subject is the timeout, or the schema should
require `down` and a rule should check it agrees with the probes. Needs Graham's call on which.
