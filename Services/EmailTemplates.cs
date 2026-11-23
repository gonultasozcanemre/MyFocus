using System.Net;
using System.Text;
using MyFocus.Extensions;
using MyFocus.Models;

namespace MyFocus.Services;

public static class EmailTemplates
{
    private static string Layout(string title, string content) => $"""
        <div style="font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:0 auto;color:#1f2937">
          <div style="background:#4f46e5;color:#fff;padding:18px 24px;border-radius:10px 10px 0 0">
            <h2 style="margin:0;font-size:20px">MyFocus</h2>
          </div>
          <div style="border:1px solid #e5e7eb;border-top:0;padding:24px;border-radius:0 0 10px 10px">
            <h3 style="margin-top:0">{WebUtility.HtmlEncode(title)}</h3>
            {content}
          </div>
          <p style="font-size:12px;color:#9ca3af;text-align:center">Bu mail MyFocus tarafından otomatik gönderilmiştir.</p>
        </div>
        """;

    private static string Button(string url, string text) =>
        $"""<p><a href="{WebUtility.HtmlEncode(url)}" style="display:inline-block;background:#4f46e5;color:#fff;padding:10px 18px;border-radius:8px;text-decoration:none">{text}</a></p>""";

    public static string ConfirmEmail(string name, string url) => Layout("E-posta adresinizi doğrulayın",
        $"<p>Merhaba {WebUtility.HtmlEncode(name)},</p><p>MyFocus'a hoş geldiniz! Hesabınızı etkinleştirmek için aşağıdaki butona tıklayın.</p>{Button(url, "E-postamı Doğrula")}");

    public static string ResetPassword(string name, string url) => Layout("Şifre sıfırlama",
        $"<p>Merhaba {WebUtility.HtmlEncode(name)},</p><p>Şifrenizi sıfırlamak için aşağıdaki butona tıklayın. Bu link <b>1 saat</b> geçerlidir ve tek kullanımlıktır.</p>{Button(url, "Şifremi Sıfırla")}<p style=\"color:#6b7280;font-size:13px\">Bu isteği siz yapmadıysanız bu maili görmezden gelebilirsiniz.</p>");

    public static string DailyReminder(string name, IReadOnlyList<TodoTask> today, IReadOnlyList<TodoTask> overdue, string tasksUrl)
    {
        var sb = new StringBuilder();
        sb.Append($"<p>Merhaba {WebUtility.HtmlEncode(name)},</p>");
        sb.Append($"<p>Gün bitmeden hatırlatalım: <b>{today.Count}</b> göreviniz bugün tamamlanmayı bekliyor");
        sb.Append(overdue.Count > 0 ? $", ayrıca <b style=\"color:#dc2626\">{overdue.Count}</b> geciken göreviniz var.</p>" : ".</p>");

        if (today.Count > 0) sb.Append(List("Bugün", today, "#4f46e5"));
        if (overdue.Count > 0) sb.Append(List("Gecikenler", overdue, "#dc2626"));

        sb.Append(Button(tasksUrl, "Görevlerime Git"));
        return Layout("Tamamlanmamış görevleriniz var", sb.ToString());
    }

    private static string List(string header, IEnumerable<TodoTask> tasks, string color)
    {
        var sb = new StringBuilder($"<h4 style=\"color:{color};margin-bottom:6px\">{header}</h4><ul style=\"padding-left:18px;margin-top:0\">");
        foreach (var t in tasks)
        {
            var time = t.DueTime is { } tm ? $" · {tm:HH\\:mm}" : "";
            var date = header == "Gecikenler" ? $" · {t.DueDate:dd.MM.yyyy}" : "";
            sb.Append($"<li style=\"margin-bottom:4px\"><b>{WebUtility.HtmlEncode(t.Title)}</b> <span style=\"color:#6b7280\">({t.Category.GetDisplayName()} · {t.Priority.GetDisplayName()}{date}{time})</span></li>");
        }
        return sb.Append("</ul>").ToString();
    }
}
