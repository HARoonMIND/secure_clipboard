using System.Collections.ObjectModel;
using SecureClipboard.Models;

namespace SecureClipboard.Services;

/// <summary>
/// In-memory clipboard history stack. New items go on top;
/// pinned items survive trimming and "clear".
/// </summary>
public class ClipboardHistory
{
    private readonly StorageService _storage;

    public ObservableCollection<ClipItem> Items { get; } = new();
    public int MaxItems { get; set; } = 30;

    /// <summary>Latest item flagged as a probable password, awaiting user choice.</summary>
    public ClipItem? Suggested { get; private set; }

    /// <summary>Raised when a newly captured text looks like a password.</summary>
    public event Action<ClipItem>? SuggestionDetected;

    public ClipboardHistory(StorageService storage) => _storage = storage;

    public void Load()
    {
        foreach (var item in _storage.Load().OrderByDescending(i => i.Timestamp))
            Items.Add(item);
    }

    public void AddText(string text)
    {
        var existing = Items.FirstOrDefault(i => i.IsText && i.Text == text);
        if (existing != null) { MoveToTop(existing); return; }

        var item = new ClipItem { Kind = ClipKind.Text, Text = text };
        Items.Insert(0, item);
        TrimExcess();
        Save();

        if (PasswordHeuristics.LooksLikePassword(text))
        {
            Suggested = item;
            SuggestionDetected?.Invoke(item);
        }
    }

    public void AddImage(byte[] png)
    {
        var hash = ImageUtil.Hash(png);
        var existing = Items.FirstOrDefault(i => i.IsImage && i.ImageHash == hash);
        if (existing != null) { MoveToTop(existing); return; }

        var item = new ClipItem
        {
            Kind = ClipKind.Image,
            ImageBytes = png,
            ImageHash = hash,
            Thumb = ImageUtil.Decode(png, 360)
        };
        item.ImagePath = _storage.WriteImage(item, png);
        Items.Insert(0, item);
        TrimExcess();
        Save();
    }

    public void Remove(ClipItem item)
    {
        Items.Remove(item);
        if (Suggested == item) Suggested = null;
        if (item.ImagePath != null) _storage.DeleteImage(item.ImagePath);
        Save();
    }

    public void ClearSuggestion() => Suggested = null;

    public void ClearNonPinned()
    {
        foreach (var item in Items.Where(i => !i.IsPinned).ToList())
            Remove(item);
    }

    public void ToggleSecret(ClipItem item)
    {
        item.IsSecret = !item.IsSecret;
        item.IsRevealed = false;
        if (item.IsImage) _storage.ReprotectImage(item);
        if (Suggested == item && item.IsSecret) Suggested = null;
        Save();
    }

    public void TogglePin(ClipItem item)
    {
        item.IsPinned = !item.IsPinned;
        Save();
    }

    public void Save() => _storage.Save(Items);

    public byte[]? GetImageBytes(ClipItem item) => item.ImageBytes;

    public void TrimExcess()
    {
        while (Items.Count > MaxItems)
        {
            var victim = Items.LastOrDefault(i => !i.IsPinned);
            if (victim == null) break;
            Items.Remove(victim);
            if (victim.ImagePath != null) _storage.DeleteImage(victim.ImagePath);
        }
    }

    private void MoveToTop(ClipItem item)
    {
        var idx = Items.IndexOf(item);
        if (idx > 0) Items.Move(idx, 0);
        item.BumpTimestamp();
        Save();
    }
}
