using MongoDB.Bson;

namespace TheRoundRobin.Api.Templates;

/// <summary>
/// The worked-table template: one worked example at the top, a table of candidates below it, and
/// timed steps that knock candidates out one column at a time until one is left.
///
/// <para>
/// Rules taken from TheRoundRobin/Resources/Raw/js/templates/worked-table.js. The relationship
/// that matters, and the one easiest to get wrong, is that a row's outAt is a 1-based column
/// number and also the step at which that row drops out; exactly one row carries null and wins.
/// </para>
/// </summary>
public sealed class WorkedTableSchema : ITemplateSchema
{
    public string Name => "worked-table";

    public string Summary =>
        "A worked example and a comparison table whose rows are eliminated one column at a time. " +
        "Suits matching order, precedence rules and selection algorithms.";

    public IReadOnlyList<TemplateProblem> Validate(BsonDocument? c)
    {
        var p = new List<TemplateProblem>();
        if (c is null || c.ElementCount == 0)
        {
            p.Add(new("content", "There is no animation content."));
            return p;
        }

        var duration = Num(c, "duration");
        if (duration is null) p.Add(new("content.duration", "Required: the length of the animation in seconds."));
        else if (duration <= 0) p.Add(new("content.duration", "Must be greater than zero."));
        var end = duration ?? double.MaxValue;

        if (Str(c, "exampleLabel") is null) p.Add(new("content.exampleLabel", "Required, e.g. \"INCOMING CONNECTION\"."));
        if (Str(c, "tableLabel") is null) p.Add(new("content.tableLabel", "Required: the heading above the table."));

        var example = Arr(c, "example");
        if (example is null || example.Count == 0)
            p.Add(new("content.example", "Required: at least one chip describing the worked example."));
        else
            for (var i = 0; i < example.Count; i++)
            {
                if (example[i] is not BsonDocument chip) { p.Add(new($"content.example[{i}]", "Must be an object.")); continue; }
                if (Str(chip, "label") is null) p.Add(new($"content.example[{i}].label", "Required, e.g. \"DESTINATION\"."));
                if (Str(chip, "value") is null) p.Add(new($"content.example[{i}].value", "Required, e.g. \"192.0.2.10\"."));
            }

        var columns = Arr(c, "columns");
        var columnCount = columns?.Count ?? 0;
        if (columns is null || columnCount == 0)
            p.Add(new("content.columns", "Required: one heading per comparison, compared left to right."));

        var widths = Arr(c, "columnWidths");
        if (widths is not null && widths.Count != columnCount)
            p.Add(new("content.columnWidths",
                $"There are {widths.Count} widths but {columnCount} columns; give one per column or omit it entirely."));

        var steps = Arr(c, "steps");
        var lastStep = (steps?.Count ?? 0) - 1;
        if (steps is null || steps.Count < 2)
            p.Add(new("content.steps", "Required: an opening step at 0 and one step per column. " +
                "Step 1 compares column 1, so there should be one more step than there are columns."));
        else
        {
            if (Num(steps[0] as BsonDocument ?? [], "at") is not 0)
                p.Add(new("content.steps[0].at", "The first step must be at 0: it is the opening state, before any column is compared."));
            if (lastStep != columnCount && columnCount > 0)
                p.Add(new("content.steps",
                    $"There are {lastStep} comparison steps but {columnCount} columns. Step N highlights column N, " +
                    "so steps should be the columns plus one opening step."));

            double? previous = null;
            for (var i = 0; i < steps.Count; i++)
            {
                var at = $"content.steps[{i}]";
                if (steps[i] is not BsonDocument step) { p.Add(new(at, "Must be an object.")); continue; }
                if (Str(step, "caption") is null) p.Add(new($"{at}.caption", "Required: the line shown during this step."));
                var t = Num(step, "at");
                if (t is null) p.Add(new($"{at}.at", "Required."));
                else
                {
                    if (t < 0) p.Add(new($"{at}.at", "A time cannot be negative."));
                    else if (t > end) p.Add(new($"{at}.at", $"Past the animation's duration of {end}."));
                    if (previous is not null && t <= previous) p.Add(new($"{at}.at", "Step times must increase."));
                    previous = t;
                }
            }
        }

        var rows = Arr(c, "rows");
        if (rows is null || rows.Count == 0)
            p.Add(new("content.rows", "Required: the candidates being compared."));
        else
        {
            var winners = 0;
            for (var i = 0; i < rows.Count; i++)
            {
                var at = $"content.rows[{i}]";
                if (rows[i] is not BsonDocument row) { p.Add(new(at, "Must be an object.")); continue; }
                if (Str(row, "name") is null) p.Add(new($"{at}.name", "Required, e.g. \"vs_a\"."));

                var cells = Arr(row, "cells");
                if (cells is null) p.Add(new($"{at}.cells", "Required: one value per column."));
                else if (columnCount > 0 && cells.Count != columnCount)
                    p.Add(new($"{at}.cells", $"{cells.Count} values but {columnCount} columns; there must be one per column."));

                if (!row.TryGetValue("outAt", out var outAt))
                    p.Add(new($"{at}.outAt", "Required: the 1-based column that eliminates this row, or null for the winner."));
                else if (outAt.IsBsonNull) winners++;
                else
                {
                    var n = Number(outAt);
                    if (n is null || n != Math.Floor(n.Value))
                        p.Add(new($"{at}.outAt", "Must be a whole number, or null for the winner."));
                    else if (n < 1 || (columnCount > 0 && n > columnCount))
                        p.Add(new($"{at}.outAt",
                            $"Must be between 1 and {columnCount}: it is the column that knocks this row out."));
                }
            }
            if (winners == 0) p.Add(new("content.rows", "Exactly one row must have outAt: null; that row is the winner."));
            else if (winners > 1) p.Add(new("content.rows", $"{winners} rows have outAt: null, but only one can win."));
        }

        return p;
    }

    private static BsonArray? Arr(BsonDocument d, string f) => d.TryGetValue(f, out var v) && v is BsonArray a ? a : null;
    private static string? Str(BsonDocument d, string f) => d.TryGetValue(f, out var v) && v.IsString && v.AsString.Length > 0 ? v.AsString : null;
    private static double? Num(BsonDocument d, string f) => d.TryGetValue(f, out var v) ? Number(v) : null;
    private static double? Number(BsonValue v) => v.IsNumeric ? v.ToDouble() : null;

    public BsonDocument Schema => new()
    {
        ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
        ["title"] = "worked-table",
        ["description"] =
            "Animation content for the worked-table template. A worked example at the top, then a " +
            "table whose rows are eliminated column by column. Step N highlights column N; a row " +
            "with outAt N drops out at step N; the single row with outAt null wins at the last step.",
        ["type"] = "object",
        ["required"] = new BsonArray { "duration", "exampleLabel", "example", "tableLabel", "columns", "rows", "steps" },
        ["properties"] = new BsonDocument
        {
            ["duration"] = F("number", "Total length in seconds."),
            ["exampleLabel"] = F("string", "Heading over the chips, e.g. \"INCOMING CONNECTION\"."),
            ["example"] = new BsonDocument
            {
                ["type"] = "array",
                ["minItems"] = 1,
                ["description"] = "The worked example, as labelled chips.",
                ["items"] = new BsonDocument
                {
                    ["type"] = "object",
                    ["required"] = new BsonArray { "label", "value" },
                    ["properties"] = new BsonDocument
                    {
                        ["label"] = F("string", "Small upper-case label."),
                        ["value"] = F("string", "The value being matched.")
                    }
                }
            },
            ["tableLabel"] = F("string", "Heading over the table."),
            ["columns"] = new BsonDocument
            {
                ["type"] = "array",
                ["minItems"] = 1,
                ["description"] = "One heading per comparison, in the order they are applied. Numbered 1..n on screen.",
                ["items"] = new BsonDocument { ["type"] = "string" }
            },
            ["columnWidths"] = new BsonDocument
            {
                ["type"] = "array",
                ["description"] = "Optional CSS widths, one per column, e.g. \"1fr\" or \"44px\". Omit for equal columns.",
                ["items"] = new BsonDocument { ["type"] = "string" }
            },
            ["nameWidth"] = F("string", "Optional CSS width of the leading name column. Defaults to 38px."),
            ["winLabel"] = F("string", "Optional text in the result column for the winning row. Defaults to MATCH."),
            ["rows"] = new BsonDocument
            {
                ["type"] = "array",
                ["minItems"] = 1,
                ["description"] = "The candidates. Exactly one must have outAt null.",
                ["items"] = new BsonDocument
                {
                    ["type"] = "object",
                    ["required"] = new BsonArray { "name", "cells", "outAt" },
                    ["properties"] = new BsonDocument
                    {
                        ["name"] = F("string", "Row name, e.g. \"vs_a\"."),
                        ["cells"] = new BsonDocument
                        {
                            ["type"] = "array",
                            ["description"] = "One value per column, in column order.",
                            ["items"] = new BsonDocument { ["type"] = "string" }
                        },
                        ["outAt"] = new BsonDocument
                        {
                            ["type"] = new BsonArray { "integer", "null" },
                            ["minimum"] = 1,
                            ["description"] =
                                "The 1-based column that eliminates this row, which is also the step at " +
                                "which it drops out. null means it survives and is marked as the match."
                        }
                    }
                }
            },
            ["steps"] = new BsonDocument
            {
                ["type"] = "array",
                ["minItems"] = 2,
                ["description"] =
                    "The opening state at 0, then one step per column, ascending. The caption line " +
                    "shows \"Step n of m\" where m is the number of comparison steps.",
                ["items"] = new BsonDocument
                {
                    ["type"] = "object",
                    ["required"] = new BsonArray { "at", "caption" },
                    ["properties"] = new BsonDocument
                    {
                        ["at"] = F("number", "When this step begins, in seconds."),
                        ["caption"] = F("string", "The sentence shown during this step.")
                    }
                }
            }
        },
        ["x-rules"] = new BsonArray
        {
            "steps[0].at must be 0 and step times must increase.",
            "There should be one more step than there are columns: step 0 is the opening state and step N compares column N.",
            "Every row needs exactly one cell per column.",
            "A row's outAt is between 1 and the number of columns, or null.",
            "Exactly one row may have outAt null; that row is the winner.",
            "columnWidths, if given, must have one entry per column."
        }
    };

    private static BsonDocument F(string type, string description) =>
        new() { ["type"] = type, ["description"] = description };
}
