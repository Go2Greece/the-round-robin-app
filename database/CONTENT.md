# Writing an insight

One insight is one document in `rr_insights`. It has three parts: a header, a diagram script and the text.
The app draws the diagram itself from the script. There is no HTML, image or video in the database.

To add one: copy a `put("rr_insights", { ... })` block in `seed.js`, change it, and run the seed again from mongosh:

    load("C:/Users/Graham/source/repos/the-round-robin-app/database/seed.js")

Running the seed twice is safe. Each document is matched on its `slug` and replaced.

## 1. Header

| Field | Meaning |
|---|---|
| `slug` | Unique id, lower case with hyphens, for example `f5-oneconnect`. Never change it once published. |
| `vendor` | Vendor slug from `rr_vendors`: `f5`, `netscaler`, `cloudflare`, `aws`, `azure`, `imperva`. |
| `vendorLabel` | How the vendor shows above the title, for example `F5 BIG-IP`. |
| `product` | Product or module, for example `LTM`. |
| `title` | The headline. Over 26 characters it is set slightly smaller and may run to two lines. |
| `publishDate` | The day it is delivered. The newest published insight for a vendor is its Today insight; older ones are History. |
| `durationSeconds`, `durationLabel` | Length of the animation, and the text shown for it. |
| `status` | `published` shows in the app. Anything else, such as `draft`, is hidden. |
| `template` | Which drawing the app uses: `connection-flow` or `worked-table`. |

## 2. Text

| Field | Meaning |
|---|---|
| `body` | The paragraphs under the diagram, in order. Wrap a value in backticks to set it in the code font. |
| `further` | Optional further-reading link: `{ "label": "...", "url": "..." }`, or `null`. |

## 3. Diagram script: `worked-table`

One example at the top, then a table of candidates. Each step compares one column and knocks candidates out,
until one is left. Use it for "which one wins?" subjects: matching order, selection order, precedence.
Examples in the seed: `f5-vs-precedence`, `f5-snat-automap`, `f5-least-connections`.

| Field | Meaning |
|---|---|
| `duration` | Seconds. |
| `exampleLabel`, `example` | The heading and up to three label and value chips describing the case being worked. |
| `tableLabel` | Heading above the table. |
| `columns` | The things compared, in the order they are compared. Step 1 compares column 1, step 2 column 2. |
| `rows` | The candidates. `name`, one `cells` value per column, and `outAt`: the step at which it drops out. The winner has `outAt: null`. |
| `steps` | Captions. The first, `at: 0`, sets the scene. Then one per column, each with the second it appears. |
| `nameWidth`, `columnWidths`, `winLabel` | Optional. Width of the name column (default `38px`), a width per column (default equal), and the word shown on the winner (default `MATCH`). |

## 4. Diagram script: `connection-flow`

Clients on the left, a proxy in the middle, one server on the right, with packets travelling along the links
and a caption for each moment. Use it for anything about connections: reuse, handshakes, translation, persistence.
Example in the seed: `f5-oneconnect`.

| Field | Meaning |
|---|---|
| `duration` | Seconds. |
| `labels` | The two side headings and the second they appear. |
| `clients` | Up to three. `id`, `name`, `address`, `appearAt`, the `link` timing (when its connection starts and is up) and the `active` window. |
| `proxy` | `name`, `listener`, `profile`, `appearAt`, and the windows when it is `processing` or its profile is highlighted. |
| `server` | `name`, `address`, `appearAt`, its `link` timing, the windows when the connection is `inUse`, and the idle and busy notes. |
| `packets` | Each packet: `start` and `end` seconds, which `link` it travels (a client id or `server`), `dir` (`in` towards the server, `out` towards the client) and its `label`. |
| `captions` | Each caption: `at` seconds and `text`. |
| `parts` | The seconds at which each part of the story begins. Captions are prefixed "Part N of M". |
| `summary` | Timing of the closing comparison: the seconds between which the client-side count shows, and when the server-side count appears. |

## A new kind of diagram

If a subject fits neither template, it needs a new template in the app (a file in
`TheRoundRobin/Resources/Raw/js/templates/`) and an app update. The document then names that template.
