# TheRoundRobin.Mcp

An MCP server for authoring The Round Robin content, so a model can create and edit insights
directly rather than through the public API.

Empty on purpose: it starts, completes the MCP handshake over stdin and stdout, and advertises no
tools.

## Adding a tool

Create `Tools/SomethingTools.cs`:

```csharp
using System.ComponentModel;
using ModelContextProtocol.Server;

namespace TheRoundRobin.Mcp.Tools;

[McpServerToolType]
public static class SomethingTools
{
    [McpServerTool, Description("What this does, for the model to read.")]
    public static string DoIt(string argument) => "result";
}
```

`WithToolsFromAssembly()` in `Program.cs` finds it. Nothing else to register.

A server with no tools does not advertise the `tools` capability, so `tools/list` answers
"not available" until the first tool exists. That is correct MCP behaviour, not a fault.

## Running it

```
dotnet run --project TheRoundRobin.Mcp
```

It speaks MCP on stdin and stdout, so every log line goes to stderr. Anything written to stdout
that is not a protocol message will break the client.

## Secrets

This project has its own user-secrets id, `eu-approxee-theroundrobin-mcp`. Put the Mongo
connection string or API keys there, never in the repository.
