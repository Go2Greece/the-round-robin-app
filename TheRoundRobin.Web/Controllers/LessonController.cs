using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace TheRoundRobin.Web.Controllers;

/// <summary>
/// A lesson's own page on the website, for reading on a computer, printing, or sending on.
///
/// <para>
/// It reads the same mobile endpoint the app reads, so the page and the app can never disagree
/// about what a lesson says: there is one copy of the content and it is in the database. The
/// page is only served when the lesson carries <c>publishToWeb</c>, which is the checkbox in the
/// Admin; anything else is a 404, so ticking the box is what publishes the page and unticking it
/// is what takes it away.
/// </para>
/// </summary>
[Route("lesson")]
public sealed class LessonController(IHttpClientFactory factory, IConfiguration config, ILogger<LessonController> log) : Controller
{
    [HttpGet("{slug}")]
    public async Task<IActionResult> Index(string slug, CancellationToken ct)
    {
        // The slug is the whole address, so it is checked before it is used in one. The app's
        // own rule is the same expression; anything else cannot name a lesson and is not worth
        // a request to the API.
        if (!System.Text.RegularExpressions.Regex.IsMatch(slug ?? "", "^[a-z0-9]+(-[a-z0-9]+)*$"))
            return NotFound();

        var apiBase = config["Api:BaseAddress"] ?? "http://localhost:5080/";
        var client = factory.CreateClient("api");
        client.BaseAddress = new Uri(apiBase);
        client.Timeout = TimeSpan.FromSeconds(10);

        JsonNode? lesson;
        try
        {
            using var response = await client.GetAsync($"api/insights/{slug}", ct);
            if (!response.IsSuccessStatusCode) return NotFound();
            lesson = JsonNode.Parse(await response.Content.ReadAsStringAsync(ct));
        }
        catch (Exception e)
        {
            // A page that cannot be built is not a page that does not exist: say so with a 502
            // rather than tell the reader their link is wrong.
            log.LogWarning(e, "Could not read lesson {Slug} from the API at {Api}.", slug, apiBase);
            return StatusCode(502);
        }

        if (lesson is null) return NotFound();

        // The flag is the publication decision. Absent reads as false, which is every lesson
        // written before the checkbox existed.
        if (lesson["publishToWeb"]?.GetValue<bool>() != true) return NotFound();

        return View(lesson);
    }
}
