using System.ComponentModel.DataAnnotations;
using System.Reflection;
using MyFocus.Models;

namespace MyFocus.Extensions;

public static class EnumExtensions
{
    public static string GetDisplayName(this Enum value) =>
        value.GetType().GetMember(value.ToString()).FirstOrDefault()
             ?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();

    public static string BadgeClass(this TaskPriority p) => p switch
    {
        TaskPriority.Oncelikli => "bg-danger",
        TaskPriority.Normal => "bg-primary",
        _ => "bg-secondary"
    };

    public static string BadgeClass(this TodoStatus s) => s switch
    {
        TodoStatus.Tamamlandi => "bg-success",
        TodoStatus.DevamEdiyor => "bg-warning text-dark",
        _ => "bg-light text-dark border"
    };

    public static string Icon(this TaskCategory c) => c switch
    {
        TaskCategory.Ozel => "bi-person-heart",
        TaskCategory.Is => "bi-briefcase",
        TaskCategory.Okul => "bi-mortarboard",
        _ => "bi-house"
    };

    /// <summary>Grafiklerde ve rozetlerde kullanılan kategori renkleri.</summary>
    public static string Color(this TaskCategory c) => c switch
    {
        TaskCategory.Ozel => "#ec4899",
        TaskCategory.Is => "#4f46e5",
        TaskCategory.Okul => "#f59e0b",
        _ => "#10b981"
    };
}
