using Microsoft.AspNetCore.Mvc;
using TheRoundRobin.Admin.Models;

namespace TheRoundRobin.Admin.Controllers;

public class HomeController : Controller
{
    // GET /
    // Mock figures for now. These come from the API once it is wired up.
    public IActionResult Index() => View(MockDashboard.Build());
}
