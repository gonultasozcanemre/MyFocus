using System.ComponentModel.DataAnnotations;
using MyFocus.Models;

namespace MyFocus.ViewModels;

public class TaskFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Başlık zorunludur.")]
    [MaxLength(150, ErrorMessage = "Başlık en fazla 150 karakter olabilir.")]
    [Display(Name = "Başlık")]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessage = "Açıklama en fazla 1000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Display(Name = "Kategori")]
    public TaskCategory Category { get; set; } = TaskCategory.Gundelik;

    [Display(Name = "Öncelik")]
    public TaskPriority Priority { get; set; } = TaskPriority.Normal;

    [Display(Name = "Durum")]
    public TodoStatus Status { get; set; } = TodoStatus.Yapilacak;

    [Required(ErrorMessage = "Son tarih zorunludur.")]
    [Display(Name = "Son Tarih")]
    public DateOnly DueDate { get; set; }

    [Display(Name = "Saat (isteğe bağlı)")]
    public TimeOnly? DueTime { get; set; }
}

public enum TaskView
{
    [Display(Name = "Tümü")] Tumu,
    [Display(Name = "Bugün")] Bugun,
    [Display(Name = "Gecikenler")] Gecikenler,
    [Display(Name = "Yaklaşanlar")] Yaklasanlar,
    [Display(Name = "Tamamlananlar")] Tamamlananlar
}

public class TaskFilter
{
    public string? Q { get; set; }
    public TaskCategory? Category { get; set; }
    public TaskPriority? Priority { get; set; }
    public TodoStatus? Status { get; set; }
    public TaskView View { get; set; } = TaskView.Tumu;
    public string Sort { get; set; } = "date";
}

public class TaskListViewModel
{
    public TaskFilter Filter { get; set; } = new();
    public List<TodoTask> Tasks { get; set; } = [];
    public DateOnly Today { get; set; }
    public Dictionary<TaskView, int> Counts { get; set; } = [];
}
