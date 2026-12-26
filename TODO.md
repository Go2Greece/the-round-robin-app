# The Round Robin: what is open

The backlog. `CLAUDE.md` records what was decided and what exists; this records what is left and
what each thing is waiting on. Written 26 December 2026.

Nothing here is urgent. The application builds, 88 tests pass, and every module in the Admin that
is not listed as a stub works end to end.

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
