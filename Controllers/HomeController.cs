using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace ThuCongMyNghe.Controllers;

public sealed class HomeController(IWebHostEnvironment env) : Controller
{
    [Route("Home/Error")]
    public IActionResult Error() => View();

    /// <summary>Ghi nguồn và giấy phép ảnh sản phẩm lấy từ Wikimedia Commons (bắt buộc với giấy phép CC BY / CC BY-SA).</summary>
    public IActionResult Credits()
    {
        var path = Path.Combine(env.WebRootPath, "images", "catalog", "credits.json");
        var credits = System.IO.File.Exists(path)
            ? JsonSerializer.Deserialize<Dictionary<string, ImageCredit>>(System.IO.File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!.Values.OrderBy(x => x.File).ToList()
            : [];
        return View(credits);
    }
}

public sealed record ImageCredit(string File, string Title, string Author, string License, string? LicenseUrl, string Source);
