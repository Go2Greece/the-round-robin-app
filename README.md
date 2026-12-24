# The Round Robin: Android test build

A .NET MAUI app that shows the approved UI designs on a real phone, running on bundled sample data.
Sign-in, billing, notifications and the backend are not connected: buttons simply move to the next screen.

## Run it

1. Open `TheRoundRobin.sln` in Visual Studio (Windows, with the ".NET Multi-platform App UI development" workload).
2. In the drop-down beside the green arrow choose an Android emulator, or your phone under Android Local Devices
   (USB debugging must be on).
3. Press Run. The first build takes a few minutes.

If Visual Studio says the target framework is not installed, open `TheRoundRobin/TheRoundRobin.csproj`,
change `net10.0-android` to the version you have, and rebuild.

## How it is put together

| Part | Where | What it is |
|---|---|---|
| App shell | `TheRoundRobin/*.cs`, `Platforms/Android` | One page holding a web view. C#, about 60 lines. |
| Screens | `Resources/Raw/js/views.js`, `css/app.css` | Every screen, built from the data. |
| Routing and actions | `Resources/Raw/js/app.js` | Navigation, header, bottom bar, button handlers. |
| Templates | `Resources/Raw/js/templates/` | `connection-flow` (animated) and `worked-table` (stepped). |
| Sample data | `Resources/Raw/data/` | Shaped like the documents the backend will serve from MongoDB Atlas. |
| Fonts | `Resources/Raw/fonts/` | Fira Sans and Fira Mono, bundled (SIL Open Font Licence). |

The templates live in the app. An insight is only data: it names its template and supplies the content
(`data/insights.js`). To go live, replace the `data/*.js` files with calls to the API; the templates and
screens do not change.

The data files are `.js`, not `.json`, because a web view cannot fetch local JSON files. Each one holds a
plain JSON document assigned to a variable.

## What works in this build

- Welcome, free-trial onboarding with live price calculation, restore purchases.
- Today with vendor tabs. F5 shows Understanding OneConnect: an 80-second animation with play, pause,
  seek, restart and captions.
- History and Saved with vendor filter, search and working bookmarks. "Virtual server precedence" in
  History (Monday 21 December) opens the second template.
- Profile: working week, delivery hour picker, switches, manage vendors, manage subscription
  (free-trial and active states).
- Alerts list with filters and unread state, and alert detail.
- Subscription terms and privacy policy (placeholder text).

## Known limits

- Only two insights have real content. Every other title opens a placeholder.
- Nothing is saved between launches.
- Technical copy, prices, legal text and the mascot are placeholders pending review.
- The MAUI project was written without being compiled. The web app inside it was tested in a browser.
