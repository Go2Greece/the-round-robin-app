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

var builder = Host.CreateApplicationBuilder(args);

// An MCP server over stdio talks to its client on stdout, so every log line must go to stderr or
// it would corrupt the protocol.
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Configuration.AddUserSecrets<RoundRobinOptions>(optional: true);

var options = new RoundRobinOptions();
builder.Configuration.GetSection("RoundRobin").Bind(options);
builder.Services.AddSingleton(options);

builder.Services.AddHttpClient<RoundRobinApi>(c =>
{
    c.BaseAddress = new Uri(options.ApiBase.TrimEnd('/') + "/");
    c.Timeout = TimeSpan.FromSeconds(100);
});

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();
