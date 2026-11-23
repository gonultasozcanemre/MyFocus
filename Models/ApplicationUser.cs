using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MyFocus.Models;

public class ApplicationUser : IdentityUser
{
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Akşam hatırlatma maili açık mı?</summary>
    public bool EmailNotificationsEnabled { get; set; } = true;

    /// <summary>Hatırlatma mailinin gönderileceği saat (Türkiye saati).</summary>
    public TimeOnly ReminderTime { get; set; } = new(20, 0);

    /// <summary>Aynı gün iki kez mail gitmesin diye son gönderim tarihi.</summary>
    public DateOnly? LastReminderSentOn { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<TodoTask> Tasks { get; set; } = new List<TodoTask>();
}
