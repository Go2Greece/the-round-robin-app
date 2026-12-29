using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TheRoundRobin.Admin.Controllers;

/// <summary>
/// Subscribers.
///
/// <para>
/// There are none, and there is nothing that could produce one: sign-in and billing are not
/// built, so rr_users holds nothing a person created. This page says that plainly rather than
/// showing an empty table, which would read as "nobody has subscribed" - a very different
/// thing from "nothing can subscribe yet".
/// </para>
/// </summary>
[Authorize]
[Route("admin/subscribers")]
public sealed class SubscribersController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
