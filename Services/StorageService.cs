using System.IO;
using System.Text;
using System.Text.Json;
using SecureClipboard.Models;

namespace SecureClipboard.Services;

/// <summary>
/// Persists clipboard history under %LOCALAPPDATA%\SecureClipboard.
/// Secret items are encrypted at rest with DPAPI — text goes into an
/// encrypted field in history.json, images into .enc files.
/// </summary>
public class StorageService
{
    public static readonly string RootDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SecureClipboard");

    private readonly string _imgDir = Path.Combine(RootDir, "images");
    private readonly string _historyFile = Path.Combine(RootDir, "history.json");

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = false };

    public StorageService()
    {
        Directory.CreateDirectory(RootDir);
        Directory.CreateDirectory(_imgDir);
    }

    public string ImageFilePath(string fileName) => Path.Combine(_imgDir, fileName);

    public List<ClipItem> Load()
    {
        var items = new List<ClipItem>();
        try
        {
            if (!File.Exists(_historyFile)) return items;
            var dtos = JsonSerializer.Deserialize<List<ClipDto>>(
                File.ReadAllText(_historyFile), JsonOpts) ?? new List<ClipDto>();

            foreach (var d in dtos)
            {
                var item = new ClipItem
                {
                    Id = d.Id,
                    Kind = d.Kind,
                    Timestamp = d.Timestamp,
                    IsSecret = d.IsSecret,
                    IsPinned = d.IsPinned
                };

                if (d.Kind == ClipKind.Text)
                {
                    if (d.IsSecret && d.ProtectedText != null)
                        item.Text = Encoding.UTF8.GetString(
                            Dpapi.Unprotect(Convert.FromBase64String(d.ProtectedText)));
                    else
                        item.Text = d.Text ?? "";
                }
                else if (d.Kind == ClipKind.Image && d.ImageFile != null)
                {
                    var path = ImageFilePath(d.ImageFile);
                    if (!File.Exists(path)) continue;
                    var raw = File.ReadAllBytes(path);
                    item.ImageBytes = d.IsSecret ? Dpapi.Unprotect(raw) : raw;
                    item.ImagePath = d.ImageFile;
                    item.ImageHash = ImageUtil.Hash(item.ImageBytes);
                    item.Thumb = ImageUtil.Decode(item.ImageBytes, 360);
                }

                items.Add(item);
            }
        }
        catch
        {
            // Corrupt store — start clean rather than crash the app.
            items.Clear();
        }
        return items;
    }

    public void Save(IEnumerable<ClipItem> items)
    {
        var dtos = items.Select(i =>
        {
            var d = new ClipDto
            {
                Id = i.Id,
                Kind = i.Kind,
                Timestamp = i.Timestamp,
                IsSecret = i.IsSecret,
                IsPinned = i.IsPinned,
                ImageFile = i.Kind == ClipKind.Image ? i.ImagePath : null
            };
            if (i.Kind == ClipKind.Text)
            {
                if (i.IsSecret)
                    d.ProtectedText = Convert.ToBase64String(
                        Dpapi.Protect(Encoding.UTF8.GetBytes(i.Text)));
                else
                    d.Text = i.Text;
            }
            return d;
        }).ToList();

        var tmp = _historyFile + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(dtos, JsonOpts));
        File.Move(tmp, _historyFile, overwrite: true);
    }

    /// <summary>Writes PNG bytes as .png (plain) or .enc (DPAPI) and returns the file name.</summary>
    public string WriteImage(ClipItem item, byte[] png)
    {
        var name = item.Id + (item.IsSecret ? ".enc" : ".png");
        File.WriteAllBytes(ImageFilePath(name),
            item.IsSecret ? Dpapi.Protect(png) : png);
        return name;
    }

    /// <summary>Rewrites an item's image file in the matching protection state.</summary>
    public void ReprotectImage(ClipItem item)
    {
        if (item.ImageBytes == null) return;
        if (item.ImagePath != null) DeleteImage(item.ImagePath);
        item.ImagePath = WriteImage(item, item.ImageBytes);
    }

    public void DeleteImage(string fileName)
    {
        try { File.Delete(ImageFilePath(fileName)); } catch { }
    }

    private class ClipDto
    {
        public string Id { get; set; } = "";
        public ClipKind Kind { get; set; }
        public DateTime Timestamp { get; set; }
        public bool IsSecret { get; set; }
        public bool IsPinned { get; set; }
        public string? Text { get; set; }
        public string? ProtectedText { get; set; }
        public string? ImageFile { get; set; }
    }
}
