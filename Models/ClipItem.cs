using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media.Imaging;

namespace SecureClipboard.Models;

public enum ClipKind { Text, Image }

/// <summary>
/// One clipboard history entry. Also carries the small amount of
/// presentation state the popup needs (masked/unmasked, labels).
/// </summary>
public class ClipItem : INotifyPropertyChanged
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public ClipKind Kind { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;

    /// <summary>File name under the images folder (image items only).</summary>
    public string? ImagePath { get; set; }

    /// <summary>Full PNG bytes, kept in memory (decrypted for secrets).</summary>
    public byte[]? ImageBytes { get; set; }

    /// <summary>SHA-256 of the PNG bytes, used for dedupe.</summary>
    public string? ImageHash { get; set; }

    public BitmapSource? Thumb { get; set; }

    private string _text = "";
    public string Text
    {
        get => _text;
        set { _text = value; OnChanged(); OnChanged(nameof(DisplayText)); }
    }

    private bool _isSecret;
    public bool IsSecret
    {
        get => _isSecret;
        set { _isSecret = value; OnChanged(); RefreshDerived(); }
    }

    private bool _isPinned;
    public bool IsPinned
    {
        get => _isPinned;
        set { _isPinned = value; OnChanged(); OnChanged(nameof(PinLabel)); }
    }

    private bool _isRevealed;
    public bool IsRevealed
    {
        get => _isRevealed;
        set { _isRevealed = value; OnChanged(); RefreshDerived(); }
    }

    // ---- presentation helpers ----

    public bool IsText => Kind == ClipKind.Text;
    public bool IsImage => Kind == ClipKind.Image;
    public string DisplayText => IsSecret && !IsRevealed ? "••••••••••" : Text;
    public bool ShowImageThumb => IsImage && (!IsSecret || IsRevealed);
    public bool ShowImagePlaceholder => IsImage && IsSecret && !IsRevealed;
    public string RevealLabel => IsRevealed ? "Hide" : "Show";
    public string SecureLabel => IsSecret ? "Unlock" : "Lock";
    public string PinLabel => IsPinned ? "Unpin" : "Pin";

    // Segoe MDL2 Assets glyphs: E72E = Lock, E785 = Unlock
    public string SecureGlyph => IsSecret ? "\uE785" : "\uE72E";

    public string TimeAgo
    {
        get
        {
            var d = DateTime.Now - Timestamp;
            if (d.TotalSeconds < 60) return "just now";
            if (d.TotalMinutes < 60) return $"{(int)d.TotalMinutes}m ago";
            if (d.TotalHours < 24) return $"{(int)d.TotalHours}h ago";
            if (d.TotalDays < 7) return $"{(int)d.TotalDays}d ago";
            return Timestamp.ToString("MMM d");
        }
    }

    public void BumpTimestamp()
    {
        Timestamp = DateTime.Now;
        OnChanged(nameof(TimeAgo));
    }

    private void RefreshDerived()
    {
        OnChanged(nameof(DisplayText));
        OnChanged(nameof(ShowImageThumb));
        OnChanged(nameof(ShowImagePlaceholder));
        OnChanged(nameof(RevealLabel));
        OnChanged(nameof(SecureLabel));
        OnChanged(nameof(SecureGlyph));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
