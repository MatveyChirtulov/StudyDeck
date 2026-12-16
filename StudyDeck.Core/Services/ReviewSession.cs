namespace StudyDeck.Services;

/// <summary>Условие старта сессии повторения.</summary>
public static class ReviewSession
{
    public const string NoneDueMessage = "На сегодня повторений нет.";

    public static string FormatDueToday(int count) =>
        count <= 0 ? "К повторению сегодня: нет" : $"К повторению сегодня: {count}";

    public static string DescribeAppearance(DateTime nextReviewDateUtc, DateTime nowUtc)
    {
        var days = (nextReviewDateUtc.Date - nowUtc.Date).Days;
        if (days <= 0)
        {
            return "Уже в очереди на сегодня";
        }

        if (days == 1)
        {
            return "Появится завтра";
        }

        return $"Появится через {days} дн.";
    }

    public static bool IsBlocked(int dueCount, out string message)
    {
        if (dueCount > 0)
        {
            message = string.Empty;
            return false;
        }

        message = NoneDueMessage;
        return true;
    }
}
