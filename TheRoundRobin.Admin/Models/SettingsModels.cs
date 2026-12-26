using System.ComponentModel.DataAnnotations;

namespace TheRoundRobin.Admin.Models;

/// <summary>The settings as the API returns them.</summary>
public sealed class AdministrationSettings
{
    public int LessonsPageSize { get; set; } = Defaults.LessonsPageSize;
    public int ScheduledLessonsCriticalThreshold { get; set; } = Defaults.Critical;
    public int ScheduledLessonsWarningThreshold { get; set; } = Defaults.Warning;
    public DateTime? UpdatedAt { get; set; }

    /// <summary>False when nothing is saved yet and these are the built-in defaults.</summary>
    public bool Stored { get; set; }

    public ScheduledThresholds Thresholds =>
        new(ScheduledLessonsCriticalThreshold, ScheduledLessonsWarningThreshold);

    /// <summary>The same numbers the API falls back to, so the two cannot drift apart.</summary>
    public static class Defaults
    {
        public const int LessonsPageSize = 20;
        public const int Critical = 10;
        public const int Warning = 50;
    }
}

public sealed class SettingsForm : IValidatableObject
{
    [Display(Name = "Lessons per page")]
    [Range(1, 200, ErrorMessage = "Lessons per page is between 1 and 200.")]
    public int LessonsPageSize { get; set; } = AdministrationSettings.Defaults.LessonsPageSize;

    [Display(Name = "Critical threshold")]
    [Range(1, 100000, ErrorMessage = "The critical threshold is at least 1.")]
    public int ScheduledLessonsCriticalThreshold { get; set; } = AdministrationSettings.Defaults.Critical;

    [Display(Name = "Warning threshold")]
    [Range(1, 100000, ErrorMessage = "The warning threshold is at least 1.")]
    public int ScheduledLessonsWarningThreshold { get; set; } = AdministrationSettings.Defaults.Warning;

    public DateTime? UpdatedAt { get; set; }
    public bool Stored { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext _)
    {
        if (ScheduledLessonsWarningThreshold <= ScheduledLessonsCriticalThreshold)
            yield return new ValidationResult(
                "The warning threshold has to be above the critical threshold.",
                [nameof(ScheduledLessonsWarningThreshold)]);
    }

    public static SettingsForm From(AdministrationSettings s) => new()
    {
        LessonsPageSize = s.LessonsPageSize,
        ScheduledLessonsCriticalThreshold = s.ScheduledLessonsCriticalThreshold,
        ScheduledLessonsWarningThreshold = s.ScheduledLessonsWarningThreshold,
        UpdatedAt = s.UpdatedAt,
        Stored = s.Stored
    };

    public object ToRequest() => new
    {
        lessonsPageSize = LessonsPageSize,
        scheduledLessonsCriticalThreshold = ScheduledLessonsCriticalThreshold,
        scheduledLessonsWarningThreshold = ScheduledLessonsWarningThreshold
    };
}
