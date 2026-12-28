using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TheRoundRobin.Mcp;

// The Round Robin MCP server.
//
// Lets a model work through the lesson queue: see what is waiting, read the brief, claim a
// lesson, learn what a template expects, and hand back generated content for review.
//
// It talks to the API over HTTP with the ContentGeneration key and never opens a database
// connection, so every rule the API enforces applies here. It offers no tool for publishing,
// approving or deleting, and the key it uses could not do those things even if it did.
//
// TWO TRANSPORTS, one server.
//
// stdio is the default and is what a client on the same machine uses: it starts this process and
// talks to it on standard input and output. That is unchanged.
//
// HTTP is used when RoundRobin__Transport is "http", which is how it runs in a container behind
// mcp.rr.proxy.com. The protocol calls this Streamable HTTP, and it is the transport a remote
// MCP client speaks. Cloudflare's own documentation pairs it with OAuth; this server has no
// OAuth, so it requires a bearer token instead and refuses every request without one. See the
// warning by RequireBearerToken below: a shared token is the floor, not the finished answer.

var transport = Environment.GetEnvironmentVariable("RoundRobin__Transport")?.Trim().ToLowerInvariant();

if (transport is "http")
    await RunHttpAsync(args);
else
    await RunStdioAsync(args);

static void AddShared(IServiceCollection services, IConfiguration config)
{
    var options = new RoundRobinOptions();
    config.GetSection("RoundRobin").Bind(options);
    services.AddSingleton(options);

    services.AddHttpClient<RoundRobinApi>(c =>
    {
        c.BaseAddress = new Uri(options.ApiBase.TrimEnd('/') + "/");
        c.Timeout = TimeSpan.FromSeconds(100);
    });
}

static async Task RunStdioAsync(string[] args)
{
    var builder = Host.CreateApplicationBuilder(args);

    // An MCP server over stdio talks to its client on stdout, so every log line must go to
    // stderr or it would corrupt the protocol.
    builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);
    builder.Configuration.AddUserSecrets<RoundRobinOptions>(optional: true);

    AddShared(builder.Services, builder.Configuration);
    builder.Services.AddMcpServer().WithStdioServerTransport().WithToolsFromAssembly();

    await builder.Build().RunAsync();
}

static async Task RunHttpAsync(string[] args)
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Configuration.AddUserSecrets<RoundRobinOptions>(optional: true);

    AddShared(builder.Services, builder.Configuration);
    builder.Services.AddMcpServer().WithHttpTransport().WithToolsFromAssembly();

    // The same reason as the other three: the Worker rewrites the host to "container".
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedHost | ForwardedHeaders.XForwardedProto;
        o.KnownNetworks.Clear();
        o.KnownProxies.Clear();
    });

    var app = builder.Build();
    app.UseForwardedHeaders();

    app.Use(RequireBearerToken);

    // The container readiness probe. Exempt from the token check inside the middleware, not by
    // being mapped before it: middleware runs ahead of every endpoint whatever the order here,
    // so registering this first does NOT put it outside the check. Measured: it answered 401
    // until the exemption below was added, which would have left the container never ready.
    app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
    app.MapMcp();

    await app.RunAsync();
}

// Everything but /health needs the bearer token in RoundRobin__AuthToken.
//
// This matters more here than anywhere else in the solution. The tools behind this endpoint
// create lessons, and the server carries the ContentGeneration key, so whoever can reach it can
// write to the content queue. On a public hostname that is the whole security boundary.
//
// A single shared token is the minimum that is not negligent. The protocol's own answer is
// OAuth, with a token per user that can be withdrawn; this has one secret that everyone shares
// and that cannot be revoked without redeploying. Treat it as a stopgap.
//
// With no token configured the server refuses every request rather than running open: an
// unset secret is far likelier to be a mistake than a decision.
static async Task RequireBearerToken(HttpContext ctx, RequestDelegate next)
{
    // The readiness probe comes from the Durable Object, which has no token and is asking only
    // whether the process is listening. It reveals nothing.
    if (ctx.Request.Path.Equals("/health", StringComparison.OrdinalIgnoreCase))
    {
        await next(ctx);
        return;
    }

    var expected = Environment.GetEnvironmentVariable("RoundRobin__AuthToken");

    if (string.IsNullOrWhiteSpace(expected))
    {
        ctx.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await ctx.Response.WriteAsJsonAsync(new { error = "This server has no auth token configured and will not serve requests." });
        return;
    }

    var header = ctx.Request.Headers.Authorization.ToString();
    const string scheme = "Bearer ";
    var supplied = header.StartsWith(scheme, StringComparison.OrdinalIgnoreCase)
        ? header[scheme.Length..].Trim()
        : "";

    // Fixed-time comparison, so the answer does not leak the token one character at a time.
    if (!System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.UTF8.GetBytes(supplied),
            System.Text.Encoding.UTF8.GetBytes(expected)))
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        ctx.Response.Headers.WWWAuthenticate = "Bearer";
        await ctx.Response.WriteAsJsonAsync(new { error = "A bearer token is required." });
        return;
    }

    await next(ctx);
}
