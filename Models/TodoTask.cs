using System.ComponentModel.DataAnnotations;

namespace MyFocus.Models;

public class TodoTask
{
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    public TaskCategory Category { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Normal;
    public TodoStatus Status { get; set; } = TodoStatus.Yapilacak;

    /// <summary>Görevin son günü.</summary>
    public DateOnly DueDate { get; set; }

    /// <summary>İsteğe bağlı son saat.</summary>
    public TimeOnly? DueTime { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public bool IsCompleted => Status == TodoStatus.Tamamlandi;

    public bool IsOverdue(DateOnly today) => !IsCompleted && DueDate < today;
}
