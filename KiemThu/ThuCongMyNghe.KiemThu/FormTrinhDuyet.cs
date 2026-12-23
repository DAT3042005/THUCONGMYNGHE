using AngleSharp.Html.Dom;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Xunit;

namespace ThuCongMyNghe.KiemThu;

/// <summary>Đọc form trong HTML và gửi đi đúng như trình duyệt (lấy mọi ô, giá trị mặc định, option đang chọn).</summary>
public sealed class FormTrinhDuyet
{
    public string Action { get; }
    public List<KeyValuePair<string, string>> Fields { get; }

    private FormTrinhDuyet(string action, List<KeyValuePair<string, string>> fields) { Action = action; Fields = fields; }

    public static FormTrinhDuyet Parse(string html, string selector)
    {
        var doc = new HtmlParser().ParseDocument(html);
        var form = doc.QuerySelector(selector) as IHtmlFormElement;
        Assert.True(form is not null, $"Không thấy form “{selector}”");
        var fields = new List<KeyValuePair<string, string>>();
        foreach (var el in form!.Elements)
        {
            var name = el.GetAttribute("name");
            if (string.IsNullOrEmpty(name) || el.HasAttribute("disabled")) continue;
            switch (el)
            {
                case IHtmlInputElement input:
                    var type = input.Type.ToLowerInvariant();
                    if (type is "submit" or "button" or "reset" or "image" or "file") continue;
                    if (type is "checkbox" or "radio" && !input.IsChecked) continue;
                    fields.Add(new(name, input.GetAttribute("value") ?? (type is "checkbox" or "radio" ? "on" : "")));
                    break;
                case IHtmlTextAreaElement area: fields.Add(new(name, area.TextContent.TrimStart('\n'))); break;
                case IHtmlSelectElement select:
                    var chosen = select.Options.Where(o => o.HasAttribute("selected")).ToList();
                    if (chosen.Count == 0 && !select.IsMultiple && select.Options.Length > 0) chosen.Add(select.Options[0]);
                    foreach (var o in chosen) fields.Add(new(name, o.GetAttribute("value") ?? o.TextContent));
                    break;
            }
        }
        return new FormTrinhDuyet(form.GetAttribute("action") ?? "", fields);
    }

    public FormTrinhDuyet Set(string name, string value)
    {
        Fields.RemoveAll(f => f.Key == name);
        Fields.Add(new(name, value));
        return this;
    }

    public string? Get(string name) => Fields.FirstOrDefault(f => f.Key == name).Value;

    public Task<HttpResponseMessage> SubmitAsync(HttpClient client)
    {
        var content = new MultipartFormDataContent();
        foreach (var (k, v) in Fields) content.Add(new StringContent(v), k);
        return client.PostAsync(Action, content);
    }
}

public static class RaSoatForm
{
    /// <summary>
    /// Nút mặc định của form (nút mà trình duyệt bấm khi người dùng nhấn Enter) phải là nút gửi chính của form,
    /// không được là nút có formaction riêng như “Xóa ảnh”, “Xóa khỏi giỏ”.
    /// </summary>
    public static IEnumerable<string> EnterKeyTraps(string html, string page)
    {
        var doc = new HtmlParser().ParseDocument(html);
        foreach (var form in doc.Forms.Where(f => (f.Method ?? "").Equals("post", StringComparison.OrdinalIgnoreCase)))
        {
            var hasTypingField = form.Elements.Any(e => e is IHtmlInputElement { Type: not ("hidden" or "submit" or "button" or "checkbox" or "radio" or "file") } or IHtmlTextAreaElement);
            if (!hasTypingField) continue; // không có ô gõ chữ thì không thể nhấn Enter để gửi
            var first = form.Elements.FirstOrDefault(e => e is IHtmlButtonElement { Type: "submit" } || e is IHtmlInputElement { Type: "submit" or "image" });
            if (first is null) continue;
            var formAction = first.GetAttribute("formaction");
            if (!string.IsNullOrEmpty(formAction) && formAction != form.GetAttribute("action"))
                yield return $"{page}: form {form.GetAttribute("action")} — nhấn Enter sẽ bấm “{first.TextContent.Trim()}” ({formAction})";
        }
    }
}
