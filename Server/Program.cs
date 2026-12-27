using Microsoft.Extensions.FileProviders;
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var folder = Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "wallpapers")).FullName;
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(folder), RequestPath = "/files" });

app.MapGet("/api/wallpapers", () => new DirectoryInfo(folder).GetFiles()
    .OrderByDescending(f => f.CreationTimeUtc)
    .Select(f => new { name = f.Name, url = "files/" + f.Name }));

app.MapPost("/api/wallpapers", async (IFormFile file) =>
{
    if (file.Length is 0 or > 15_000_000) return Results.BadRequest("Maximum size is 15 MB.");
    var head = new byte[4];
    await using var input = file.OpenReadStream();
    await input.ReadExactlyAsync(head);
    // Check the file's real content, not the name the client sent.
    string? ext = head is [0xFF, 0xD8, 0xFF, _] ? ".jpg" : head is [0x89, 0x50, 0x4E, 0x47] ? ".png" : null;
    if (ext is null) return Results.BadRequest("Only JPG and PNG.");
    input.Position = 0;
    await using var output = File.Create(Path.Combine(folder, Guid.NewGuid().ToString("N") + ext));
    await input.CopyToAsync(output);
    return Results.Ok();
}).DisableAntiforgery();

app.Run("http://localhost:5080");
