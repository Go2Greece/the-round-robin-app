using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TheRoundRobin.Web.Models;

namespace TheRoundRobin.Web.Controllers;

public class HomeController(IOptions<SiteSettings> site) : Controller
{
    // GET /
    public IActionResult Index() => View(site.Value);
}
