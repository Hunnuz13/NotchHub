using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace NotchHub;

public enum ClipKind { Text, Image }

public sealed class ClipItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public ClipKind Kind { get; set; }
    public string? Text { get; set; }
    public string? ImageFile { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public DateTime Date { get; set; } = DateTime.Now;
    public bool Pinned { get; set; }
}

/// Clipboard history saved in %APPDATA%\NotchHub\Clipboard. Copies that apps mark as private
/// (password managers do this) are skipped.
public sealed class ClipboardStore
{
    public static ClipboardStore Shared { get; } = new();
    public event Action? Changed;
    public List<ClipItem> Items { get; private set; } = new();

    readonly Dictionary<Guid, BitmapImage> thumbs = new();
    HwndSource? listener;
    bool ignoreNext;

    static string Folder
    {
        get
        {
            var p = Path.Combine(Paths.Data, "Clipboard");
            Directory.CreateDirectory(p);
            return p;
        }
    }
    static string IndexFile => Path.Combine(Folder, "history.json");

    ClipboardStore()
    {
        // Sample items only: the real history is neither shown nor changed
        if (Demo.Active) { Items = Demo.Clipboard(); return; }
        try
        {
            if (File.Exists(IndexFile))
                Items = JsonSerializer.Deserialize<List<ClipItem>>(File.ReadAllText(IndexFile)) ?? new();
            Items.RemoveAll(i => i.Kind == ClipKind.Image && (i.ImageFile == null || !File.Exists(Path.Combine(Folder, i.ImageFile))));
        }
        catch { Items = new(); }
    }

    /// Listens for clipboard changes through a hidden message-only window.
    public void Start()
    {
        if (Demo.Active) return;
        var p = new HwndSourceParameters("NotchHubClipboard") { ParentWindow = new IntPtr(-3), Width = 0, Height = 0 };
        listener = new HwndSource(p);
        listener.AddHook(Hook);
        Native.AddClipboardFormatListener(listener.Handle);
    }

    IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Native.WM_CLIPBOARDUPDATE)
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(ReadClipboard));
        return IntPtr.Zero;
    }

    void ReadClipboard()
    {
        if (ignoreNext) { ignoreNext = false; return; }
        for (int attempt = 0; attempt < 4; attempt++)
        {
            try
            {
                var data = Clipboard.GetDataObject();
                if (data == null) return;
                var formats = data.GetFormats();
                if (formats.Contains("ExcludeClipboardContentFromMonitorProcessing") || formats.Contains("Clipboard Viewer Ignore")) return;
                if (Clipboard.ContainsImage() && Clipboard.GetImage() is BitmapSource img) { AddImage(img); return; }
                if (Clipboard.ContainsFileDropList())
                {
                    AddFiles(Clipboard.GetFileDropList().Cast<string>());
                    return;
                }
                if (Clipboard.ContainsText()) AddText(Clipboard.GetText());
                return;
            }
            catch { Thread.Sleep(60); }   // another app is holding the clipboard
        }
    }

    void AddText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        var existing = Items.FirstOrDefault(i => i.Kind == ClipKind.Text && i.Text == text);
        if (existing != null) { Items.Remove(existing); existing.Date = DateTime.Now; Items.Insert(0, existing); }
        else Items.Insert(0, new ClipItem { Kind = ClipKind.Text, Text = text });
        Trim();
        Save();
    }

    void AddImage(BitmapSource img)
    {
        var item = new ClipItem { Kind = ClipKind.Image, ImageFile = $"{Guid.NewGuid()}.png", Width = img.PixelWidth, Height = img.PixelHeight };
        try
        {
            using var fs = File.Create(Path.Combine(Folder, item.ImageFile));
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(img));
            enc.Save(fs);
        }
        catch { return; }
        Items.Insert(0, item);
        Trim();
        Save();
    }

    static readonly string[] ImageExts = { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tif", ".tiff" };

    void AddFiles(IEnumerable<string> paths)
    {
        var list = paths.ToList();
        foreach (var p in list.Where(p => ImageExts.Contains(Path.GetExtension(p).ToLowerInvariant())))
        {
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.UriSource = new Uri(p); bmp.EndInit();
                AddImage(bmp);
            }
            catch { }
        }
        var others = list.Where(p => !ImageExts.Contains(Path.GetExtension(p).ToLowerInvariant())).ToList();
        if (others.Count > 0) AddText(string.Join(Environment.NewLine, others));
    }

    /// Files, images or text dropped on the clipboard card
    public bool ImportDropped(IDataObject data)
    {
        if (data.GetDataPresent(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop) is string[] files) { AddFiles(files); return true; }
        if (data.GetDataPresent(DataFormats.Bitmap) && data.GetData(DataFormats.Bitmap) is BitmapSource b) { AddImage(b); return true; }
        if (data.GetDataPresent(DataFormats.UnicodeText) && data.GetData(DataFormats.UnicodeText) is string t) { AddText(t); return true; }
        return false;
    }

    public void Copy(ClipItem item)
    {
        ignoreNext = true;
        try
        {
            if (item.Kind == ClipKind.Text && item.Text != null) Clipboard.SetText(item.Text);
            else if (Thumbnail(item, full: true) is BitmapSource img) Clipboard.SetImage(img);
        }
        catch { ignoreNext = false; }
        Items.Remove(item);
        item.Date = DateTime.Now;
        Items.Insert(0, item);
        Save();
    }

    public void TogglePin(ClipItem item) { item.Pinned = !item.Pinned; Save(); }

    public void Delete(ClipItem item)
    {
        Items.Remove(item);
        DeleteFile(item);
        Save();
    }

    public void ClearUnpinned()
    {
        foreach (var i in Items.Where(i => !i.Pinned).ToList()) DeleteFile(i);
        Items.RemoveAll(i => !i.Pinned);
        Save();
    }

    /// Keeps the newest unpinned items up to the limit; pinned items are always kept.
    public void Trim()
    {
        int limit = AppSettings.S.HistoryLimit, kept = 0;
        foreach (var i in Items.ToList())
        {
            if (i.Pinned) continue;
            if (++kept > limit) { Items.Remove(i); DeleteFile(i); }
        }
    }

    public void SaveToDownloads(ClipItem item)
    {
        var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        var stamp = item.Date.ToString("yyyy-MM-dd HH.mm.ss");
        try
        {
            if (item.Kind == ClipKind.Text) File.WriteAllText(Path.Combine(downloads, $"Clipboard {stamp}.txt"), item.Text ?? "");
            else if (item.ImageFile != null) File.Copy(Path.Combine(Folder, item.ImageFile), Path.Combine(downloads, $"Clipboard {stamp}.png"), true);
        }
        catch { }
    }

    public BitmapImage? Thumbnail(ClipItem item, bool full = false)
    {
        if (item.ImageFile == null) return null;
        if (!full && thumbs.TryGetValue(item.Id, out var cached)) return cached;
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            if (!full) bmp.DecodePixelWidth = 96;
            bmp.UriSource = new Uri(Path.Combine(Folder, item.ImageFile));
            bmp.EndInit();
            bmp.Freeze();
            if (!full) thumbs[item.Id] = bmp;
            return bmp;
        }
        catch { return null; }
    }

    void DeleteFile(ClipItem i)
    {
        thumbs.Remove(i.Id);
        if (i.ImageFile != null) try { File.Delete(Path.Combine(Folder, i.ImageFile)); } catch { }
    }

    void Save()
    {
        if (Demo.Active) return;
        try { File.WriteAllText(IndexFile, JsonSerializer.Serialize(Items)); } catch { }
        Changed?.Invoke();
    }
}
