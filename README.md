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

## The API (TheRoundRobin.Api)

A second project in the solution: a read-only C# web API (ASP.NET Core, .NET 10) that serves the content in the
`rr_` collections to the app. The phone never connects to the database; it calls this API.

| Address | Returns |
|---|---|
| `/api/health` | whether the API can reach the database |
| `/api/vendors` | the vendors on offer |
| `/api/insights?vendor=f5` | published insights, newest first, headers only (for History) |
| `/api/insights/today?vendor=f5` | the newest published insight for that vendor, in full |
| `/api/insights/f5-oneconnect` | one insight in full: header, template name, diagram content, paragraphs |
| `/api/alerts?type=security` | published alerts, newest first, without the detail section |
| `/api/alerts/sample-a1` | one alert in full |

### Give it the database connection (once, on your machine only)

1. In Solution Explorer right-click **TheRoundRobin.Api** and choose **Manage User Secrets**.
2. Replace the contents of the file that opens with this, using your own cluster address and password, and save:

```json
{
  "Mongo": {
    "ConnectionString": "mongodb+srv://gm_rr_mattingley:PASSWORD@CLUSTER-ADDRESS/"
  }
}
```

That file is stored in your Windows profile, outside the repository, and is never pushed.
The database name (`Go2Greece`) and the collection prefix (`rr_`) are in `appsettings.json` and hold no secret.

### Run it

Right-click **TheRoundRobin.Api**, then **Debug**, then **Start New Instance**. A browser opens on
`http://localhost:5080/api/health` and should show `{"status":"ok","database":"connected"}`.

The Android emulator reaches the same API at `http://10.0.2.2:5080`.

### Tests (TheRoundRobin.Api.Tests)

A third project. It starts the real API in memory and calls every address against the real Atlas database:
each list returns at least one item, each single item has a slug and title, OneConnect comes back with its
paragraphs and diagram script, and wrong requests get a clear 400 or 404.

The tests hold no connection string. They use the one in **Manage User Secrets** on TheRoundRobin.Api.
Load `database/seed.js` first, then in Visual Studio: **Test**, **Run All Tests**.

## The website (TheRoundRobin.Web)

A fourth project: the public page that promotes the app. ASP.NET Core MVC in C#, one page:
what it is, how it works, screenshots, vendors, price and contact.

- `Controllers/HomeController.cs` and `Views/Home/Index.cshtml` are the page. `Views/Shared/_Layout.cshtml` is the header and footer.
- Price, vendor list, contact email and the Google Play link are in `appsettings.json` under `Site`. Change them there and the page follows.
- Screenshots are in `wwwroot/img`. They were taken from the app itself.

Run it: right-click **TheRoundRobin.Web**, **Debug**, **Start New Instance**. It opens on `http://localhost:5090`.
