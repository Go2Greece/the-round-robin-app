using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TheRoundRobin.Admin.Models;

namespace TheRoundRobin.Admin.Controllers;

public class HomeController(IOptions<AdminSettings> admin) : Controller
{
    // GET /
    public IActionResult Index() => View(admin.Value);
}
