# TheRoundRobin.Mcp

An MCP server that lets a model work through The Round Robin's lesson queue: see what is waiting,
read the brief, claim a lesson, learn what an animation template expects, and hand back generated
content for review.

It talks to the API over HTTP and **never opens a database connection**, so every rule the API
enforces applies here too and cannot be sidestepped.

## What it can and cannot do

| Can | Cannot |
|---|---|
| Write a brief and queue it | Publish, approve or schedule a lesson |
| List vendors, templates and the queue | Decide when a lesson goes out |
| Read a brief, including private instructions | Delete anything |
| Claim a lesson, atomically | Review its own work |
| Validate and submit generated content | Touch users, subscriptions or payments |
| Report a generation failure | Change administrator credentials |

The furthest a lesson can be moved from here is **Awaiting Review**. A person approves and
publishes it. This is enforced three times over: there is no such tool, the content-generation key
is refused by every `/api/admin` route, and the editorial state machine has no entry that moves a
generator's lesson past Awaiting Review.

## The tools

| Tool | What it does |
|---|---|
| `create_insight` | Writes a new brief and queues it. Start lessons from nothing, one call each. |
| `list_vendors` | The vendors a lesson can be written for. |
| `list_pending_insights` | Lessons waiting to be generated. |
| `list_revision_requests` | Lessons sent back for correction, with what to fix. |
| `get_insight` | One lesson in full: brief, private instructions, previous content. |
| `claim_insight` | Takes a Pending lesson. Atomic; refuses if someone else got there first. |
| `list_templates` | The animation templates available. |
| `get_template_schema` | JSON Schema plus the renderer's own rules. Read before generating. |
| `get_example_insight` | A real published lesson using that template, as a worked example. |
| `validate_content` | Checks content without submitting, returning the same problems. |
| `submit_insight` | Hands back the generated lesson. Moves it to Awaiting Review. |
| `report_failure` | Records that generation failed, and why. |

## Configuration

Two settings, both read from the environment (or user secrets for a local run):

| Setting | Meaning |
|---|---|
| `RoundRobin__ApiBase` | Where the API is, e.g. `http://localhost:5080`. |
| `RoundRobin__ContentKey` | The ContentGeneration key: the value of `ApiKeys:ContentGeneration` on the API. |

Generate the key once and put it in both places:

```
openssl rand -hex 32
```

On the API, store it in user secrets — never in the repository:

```
dotnet user-secrets --project TheRoundRobin.Api set "ApiKeys:ContentGeneration" "<the key>"
```

## Registering it with Claude Code

There is no URL. An MCP server over stdio is a command Claude Code starts and talks to on its
standard input and output, not something listening on a port, so what you register is the command
and its two environment variables. The API it calls *is* on a port, and `RoundRobin__ApiBase` is
where you say so.


Build it first:

```
dotnet build TheRoundRobin.Mcp -c Release
```

Then add it to `.mcp.json` in the solution folder, or to your user-level Claude Code
configuration. Replace the key with your own; **do not commit a file containing it**.

```json
{
  "mcpServers": {
    "the-round-robin": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "C:\\Users\\<you>\\source\\repos\\the-round-robin-app\\TheRoundRobin.Mcp",
        "--no-build"
      ],
      "env": {
        "RoundRobin__ApiBase": "http://localhost:5080",
        "RoundRobin__ContentKey": "<the ContentGeneration key>"
      }
    }
  }
}
```

Or register it from the command line:

```
claude mcp add the-round-robin --env RoundRobin__ApiBase=http://localhost:5080 --env RoundRobin__ContentKey=<the key> -- dotnet run --project C:\Users\<you>\source\repos\the-round-robin-app\TheRoundRobin.Mcp --no-build
```

The API must be running for the tools to answer.

## An end-to-end test

1. Start the API, with the content key set.
2. In the Admin, create a lesson: vendor, title, private instructions, duration, template.
3. Press **Submit for generation**. It becomes Pending.
4. In Claude Code, ask for the queue to be worked: the model calls `list_pending_insights`,
   `get_insight`, `get_template_schema`, `get_example_insight`, `claim_insight`, then
   `submit_insight`.
5. Back in the Admin the lesson is **Awaiting Review**. Open the Preview tab and play it.
6. Approve it, or request changes and let the model have another go. The previous version is kept
   in the revision history either way.

## Adding a tool

Put a method in a class in `Tools/` marked `[McpServerToolType]`, with `[McpServerTool]` and a
`[Description]` on the method and on every parameter. `WithToolsFromAssembly()` finds it.

Keep to the rule above: nothing that publishes, approves, deletes, or touches people's accounts.

## Notes

- The protocol owns stdout, so every log line goes to stderr. Anything else written to stdout
  breaks the client.
- A server with no tools does not advertise the `tools` capability; this one has eleven, so it does.
