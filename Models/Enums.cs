using System.ComponentModel.DataAnnotations;

namespace MyFocus.Models;

public enum TaskCategory
{
    [Display(Name = "Özel")] Ozel = 0,
    [Display(Name = "İş")] Is = 1,
    [Display(Name = "Okul")] Okul = 2,
    [Display(Name = "Gündelik")] Gundelik = 3
}

/// <summary>Düşük sayı = daha yüksek öncelik (sıralama için).</summary>
public enum TaskPriority
{
    [Display(Name = "Öncelikli")] Oncelikli = 0,
    [Display(Name = "Normal")] Normal = 1,
    [Display(Name = "Zamanı Var")] ZamaniVar = 2
}

public enum TodoStatus
{
    [Display(Name = "Yapılacak")] Yapilacak = 0,
    [Display(Name = "Devam Ediyor")] DevamEdiyor = 1,
    [Display(Name = "Tamamlandı")] Tamamlandi = 2
}
