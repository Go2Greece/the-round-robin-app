using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// The Round Robin MCP server. Empty on purpose: it starts, speaks MCP over stdin and stdout, and
// advertises no tools yet.
//
// To add one, put a class in a Tools folder, mark it [McpServerToolType], mark each method
// [McpServerTool] with a [Description], and WithToolsFromAssembly() below will find it.

var builder = Host.CreateApplicationBuilder(args);

// An MCP server over stdio talks to its client on stdout, so every log line must go to stderr or
// it would corrupt the protocol.
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();
