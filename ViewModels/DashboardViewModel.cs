using MyFocus.Models;

namespace MyFocus.ViewModels;

public class DashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public DateOnly Today { get; set; }

    public int TotalCount { get; set; }
    public int CompletedCount { get; set; }
    public int TodayOpenCount { get; set; }
    public int TodayDoneCount { get; set; }
    public int OverdueCount { get; set; }
    public int InProgressCount { get; set; }

    public int CompletionRate => TotalCount == 0 ? 0 : (int)Math.Round(100.0 * CompletedCount / TotalCount);
    public int TodayRate => TodayOpenCount + TodayDoneCount == 0 ? 0 : (int)Math.Round(100.0 * TodayDoneCount / (TodayOpenCount + TodayDoneCount));

    public List<CategoryStat> Categories { get; set; } = [];
    public List<PriorityStat> OpenByPriority { get; set; } = [];
    public List<DayStat> Last7Days { get; set; } = [];

    public List<TodoTask> TodayTasks { get; set; } = [];
    public List<TodoTask> OverdueTasks { get; set; } = [];
    public List<TodoTask> UpcomingTasks { get; set; } = [];

    public bool NotificationsEnabled { get; set; }
    public TimeOnly ReminderTime { get; set; }
}

public record CategoryStat(TaskCategory Category, int Total, int Completed);
public record PriorityStat(TaskPriority Priority, int Count);
public record DayStat(DateOnly Date, int Completed, int Created);
