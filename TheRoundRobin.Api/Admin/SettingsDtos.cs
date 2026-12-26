using System.ComponentModel.DataAnnotations;

namespace TheRoundRobin.Api.Admin;

/// <summary>The settings as the Admin reads them.</summary>
public sealed record AdministrationSettings(
    int LessonsPageSize,
    int ScheduledLessonsCriticalThreshold,
    int ScheduledLessonsWarningThreshold,
    DateTime? UpdatedAt,
    bool Stored);

/// <summary>
/// A save. Validated here as well as in the browser, because the browser's validation is a
/// convenience and this is the rule.
/// </summary>
public sealed class AdministrationSettingsRequest : IValidatableObject
{
    [Range(1, 200, ErrorMessage = "Lessons per page is between 1 and 200.")]
    public int LessonsPageSize { get; set; } = SettingsDocument.Defaults.LessonsPageSize;

    [Range(1, 100000, ErrorMessage = "The critical threshold is at least 1.")]
    public int ScheduledLessonsCriticalThreshold { get; set; } = SettingsDocument.Defaults.Critical;

    [Range(1, 100000, ErrorMessage = "The warning threshold is at least 1.")]
    public int ScheduledLessonsWarningThreshold { get; set; } = SettingsDocument.Defaults.Warning;

    public IEnumerable<ValidationResult> Validate(ValidationContext _)
    {
        // Equal thresholds would leave the amber band empty, which is a setting that cannot mean
        // anything rather than one that is merely unusual.
        if (ScheduledLessonsWarningThreshold <= ScheduledLessonsCriticalThreshold)
            yield return new ValidationResult(
                "The warning threshold has to be above the critical threshold.",
                [nameof(ScheduledLessonsWarningThreshold)]);
    }
}
