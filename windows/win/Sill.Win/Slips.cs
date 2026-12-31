using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SD = System.Drawing;

namespace Sill;

sealed class Slip
{
    public int Id { get; set; }
    public string Kind { get; set; } = "t";
    public string Label { get; set; } = "";
    public string Body { get; set; } = "";
    public string? Text { get; set; }
    public string? Html { get; set; }
    public string? Rtf { get; set; }
    public byte[]? Png { get; set; }
    public string[]? Files { get; set; }
    public string App { get; set; } = "";
    public string AppPath { get; set; } = "";
    public DateTime When { get; set; } = DateTime.Now;
    [System.Text.Json.Serialization.JsonIgnore] public string Icon { get; set; } = "";
    [System.Text.Json.Serialization.JsonIgnore] public string Pic { get; set; } = "";
    [System.Text.Json.Serialization.JsonIgnore] public double PicW { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public double PicH { get; set; }
    public double Age => (DateTime.Now - When).TotalSeconds;
}

static class Clip
{
    [DllImport("user32.dll")] public static extern bool AddClipboardFormatListener(IntPtr h);
    [DllImport("user32.dll")] public static extern uint GetClipboardSequenceNumber();
    public const int WM_CLIPBOARDUPDATE = 0x031D;

    static readonly string[] Mum = { "ExcludeClipboardContentFromMonitorProcessing", "Clipboard Viewer Ignore" };

    static T? Retry<T>(Func<T> f)
    {
        for (int i = 0; i < 6; i++)
        {
            try { return f(); }
            catch (COMException) { Thread.Sleep(25); }
            catch (ExternalException) { Thread.Sleep(25); }
        }
        return default;
    }

    public static bool Set(System.Windows.IDataObject d) =>
        Retry(() => { System.Windows.Clipboard.SetDataObject(d, true); return true; });

    public static void Clear() => Retry(() => { System.Windows.Clipboard.Clear(); return true; });

    public static string? CurrentText() =>
        Retry(() => System.Windows.Clipboard.ContainsText() ? System.Windows.Clipboard.GetText() : null);

    public static Slip? Read(out bool mum)
    {
        mum = false;
        var d = Retry(System.Windows.Clipboard.GetDataObject);
        if (d == null) return null;
        return From(d, out mum, clipboard: true);
    }

    public static Slip? From(System.Windows.IDataObject d, out bool mum, bool clipboard = false)
    {
        mum = false;
        string[] F;
        try { F = d.GetFormats(false); } catch { return null; }
        if (F.Length == 0) return null;
        if (F.Any(f => Mum.Contains(f))) { mum = true; return null; }
        if (F.Contains("CanIncludeInClipboardHistory") && Dword(d, "CanIncludeInClipboardHistory") == 0) { mum = true; return null; }

        var s = new Slip();
        try
        {
            if (F.Contains(DataFormats.FileDrop) && d.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            {
                s.Files = files.Take(1).ToArray();
                return s;
            }
            if (F.Contains(DataFormats.UnicodeText) || F.Contains(DataFormats.Text))
            {
                s.Text = d.GetData(DataFormats.UnicodeText) as string ?? d.GetData(DataFormats.Text) as string;
                if (F.Contains(DataFormats.Html)) s.Html = d.GetData(DataFormats.Html) as string;
                if (F.Contains(DataFormats.Rtf)) s.Rtf = d.GetData(DataFormats.Rtf) as string;
                if (!string.IsNullOrWhiteSpace(s.Text)) return Fits(s) ? s : null;
                s.Text = s.Html = s.Rtf = null;
            }
            if (F.Contains("PNG") && d.GetData("PNG") is MemoryStream ms)
            {
                s.Png = ms.ToArray();
                return Fits(s) ? s : null;
            }
            if (clipboard && (F.Contains(DataFormats.Bitmap) || F.Contains(DataFormats.Dib)))
            {
                var b = Retry(System.Windows.Clipboard.GetImage);
                if (b != null) s.Png = Encode(Opaque(b));
                return s.Png != null && Fits(s) ? s : null;
            }
        }
        catch (Exception x) { Log.W("clipboard read failed: " + x.GetType().Name); }
        return null;
    }

    static bool Fits(Slip s) =>
        (s.Text?.Length ?? 0) * 2 + (s.Html?.Length ?? 0) * 2 + (s.Rtf?.Length ?? 0) * 2 + (s.Png?.Length ?? 0) < 30_000_000;

    static int Dword(System.Windows.IDataObject d, string f)
    {
        try { return d.GetData(f) is MemoryStream m && m.Length >= 4 ? BitConverter.ToInt32(m.ToArray(), 0) : -1; }
        catch { return -1; }
    }

    public static byte[] Encode(BitmapSource b)
    {
        var e = new PngBitmapEncoder();
        e.Frames.Add(BitmapFrame.Create(b));
        using var m = new MemoryStream();
        e.Save(m);
        return m.ToArray();
    }

    public static BitmapSource Opaque(BitmapSource b)
    {
        if (b.Format != PixelFormats.Bgra32 && b.Format != PixelFormats.Pbgra32) return b;
        var flat = new FormatConvertedBitmap(b, PixelFormats.Bgr24, null, 0);
        flat.Freeze();
        return flat;
    }

    public static byte[] VisiblePng(byte[] data)
    {
        try
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.StreamSource = new MemoryStream(data);
            b.EndInit();
            b.Freeze();
            if (b.Format != PixelFormats.Bgra32 && b.Format != PixelFormats.Pbgra32) return data;
            int stride = b.PixelWidth * 4;
            var px = new byte[stride * b.PixelHeight];
            b.CopyPixels(px, stride, 0);
            for (int i = 3; i < px.Length; i += 4) if (px[i] != 0) return data;
            return Encode(Opaque(b));
        }
        catch { return data; }
    }

    public static DataObject Out(Slip s, bool forFiles = false, bool plain = false)
    {
        var d = new DataObject();
        if (forFiles && s.Png != null && s.Files == null)
        {
            try
            {
                var dir = Path.Combine(Path.GetTempPath(), "sill-out");
                Directory.CreateDirectory(dir);
                var p = Path.Combine(dir, $"图-{s.Id}.png");
                File.WriteAllBytes(p, s.Png);
                var fc = new System.Collections.Specialized.StringCollection { p };
                d.SetFileDropList(fc);
                return d;
            }
            catch { }
        }
        if (s.Files is { Length: > 0 } f)
        {
            var c = new System.Collections.Specialized.StringCollection();
            c.AddRange(f);
            d.SetFileDropList(c);
            return d;
        }
        if (s.Text != null) d.SetData(DataFormats.UnicodeText, s.Text);
        if (!plain)
        {
            if (s.Html != null) d.SetData(DataFormats.Html, s.Html);
            if (s.Rtf != null) d.SetData(DataFormats.Rtf, s.Rtf);
        }
        if (s.Png != null)
        {
            d.SetData("PNG", new MemoryStream(s.Png));
            try
            {
                var b = Decode(s.Png);
                if (b != null) d.SetImage(b);
            }
            catch { }
        }
        if (s.Kind == "key")
        {
            d.SetData("CanIncludeInClipboardHistory", new MemoryStream(BitConverter.GetBytes(0)));
            d.SetData("CanUploadToCloudClipboard", new MemoryStream(BitConverter.GetBytes(0)));
        }
        return d;
    }

    public static DataObject OutMany(IReadOnlyList<Slip> P)
    {
        var d = new DataObject();
        var files = new List<string>();
        foreach (var s in P)
        {
            if (s.Files is { Length: > 0 } f)
            {
                files.AddRange(f);
            }
            else if (s.Png != null)
            {
                try
                {
                    var dir = Path.Combine(Path.GetTempPath(), "sill-out");
                    Directory.CreateDirectory(dir);
                    var p = Path.Combine(dir, $"图-{s.Id}.png");
                    File.WriteAllBytes(p, s.Png);
                    files.Add(p);
                }
                catch { }
            }
        }
        var texts = P.Where(s => s.Text != null).Select(s => s.Text!).ToList();
        if (texts.Count > 0) d.SetData(DataFormats.UnicodeText, string.Join("\n", texts));
        if (files.Count > 0)
        {
            var c = new System.Collections.Specialized.StringCollection();
            c.AddRange(files.ToArray());
            d.SetFileDropList(c);
        }
        if (P.Any(s => s.Kind == "key"))
        {
            d.SetData("CanIncludeInClipboardHistory", new MemoryStream(BitConverter.GetBytes(0)));
            d.SetData("CanUploadToCloudClipboard", new MemoryStream(BitConverter.GetBytes(0)));
        }
        return d;
    }

    public static BitmapSource? Decode(byte[] png)
    {
        var b = new BitmapImage();
        b.BeginInit();
        b.CacheOption = BitmapCacheOption.OnLoad;
        b.StreamSource = new MemoryStream(png);
        b.EndInit();
        b.Freeze();
        return b;
    }

    static readonly string[] PicExt = { ".png", ".jpg", ".jpeg", ".heic", ".gif", ".webp", ".bmp" };

    public static void Dress(Slip s)
    {
        if (s.Files is { Length: > 0 } f)
        {
            var p = f[0];
            s.Kind = "file";
            s.Label = Path.GetFileName(p.TrimEnd('\\'));
            if (s.Label.Length == 0) s.Label = p;
            s.Body = File.Exists(p) ? Size(new FileInfo(p).Length) : Pet.T("文件夹");
            s.Pic = Icons.OfFile(p);
            s.PicW = s.PicH = 32;
            if (PicExt.Contains(Path.GetExtension(p).ToLowerInvariant()) && File.Exists(p))
            {
                try
                {
                    var (b64, w, h) = Thumb(File.ReadAllBytes(p));
                    s.Kind = "img";
                    s.Pic = b64;
                    s.PicW = w;
                    s.PicH = h;
                }
                catch { }
            }
        }
        else if (s.Text is { } t0 && t0.Trim() is { Length: > 0 } x)
        {
            if (Keyish(x))
            {
                var y = x.Length < 16 ? "" : x;
                s.Kind = "key";
                s.Label = y.Length == 0 ? "••••••" : "*" + y[^4..];
                var m = Regex.Match(y, "^[A-Za-z]+[-_]([A-Za-z0-9]{1,5}[-_]){0,2}");
                s.Body = (m.Success ? m.Value : "") + "••••••" + (y.Length >= 4 ? y[^4..] : "");
            }
            else if (Regex.IsMatch(x, @"^https?://\S+$"))
            {
                s.Kind = "url";
                s.Label = Regex.Replace(x, @"^https?://(www\.)?", "");
            }
            else
            {
                s.Kind = "t";
                s.Label = Regex.Replace(x, @"\s+", " ");
                s.Body = x.Length > 400 ? x[..400] : x;
            }
        }
        else if (s.Png != null)
        {
            s.Kind = "img";
            s.Label = Pet.T("图");
            try
            {
                var (b64, w, h) = Thumb(s.Png);
                s.Pic = b64;
                s.PicW = w;
                s.PicH = h;
            }
            catch { }
        }
        if (s.Label.Length > 120) s.Label = s.Label[..120];
        if (s.AppPath.Length > 0) s.Icon = Icons.OfFile(s.AppPath);
    }

    static (string b64, double w, double h) Thumb(byte[] data)
    {
        data = VisiblePng(data);
        using var src = SD.Image.FromStream(new MemoryStream(data));
        double k = Math.Min(1, 360.0 / Math.Max(1, src.Width));
        int w = Math.Max(1, (int)(src.Width * k)), h = Math.Max(1, (int)(src.Height * k));
        using var b = new SD.Bitmap(w, h);
        using (var g = SD.Graphics.FromImage(b))
        {
            g.InterpolationMode = SD.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(src, 0, 0, w, h);
        }
        using var m = new MemoryStream();
        b.Save(m, SD.Imaging.ImageFormat.Png);
        return (Convert.ToBase64String(m.ToArray()), w, h);
    }

    static string Size(long n)
    {
        if (n < 1000) return n + " B";
        string[] u = { "KB", "MB", "GB", "TB" };
        double v = n;
        int i = -1;
        while (v >= 1000 && i < u.Length - 1) { v /= 1000; i++; }
        return (v >= 100 ? v.ToString("0") : v.ToString("0.#")) + " " + u[i];
    }

    static bool Hit(string s, string p) => Regex.IsMatch(s, p);

    public static bool Keyish(string t)
    {
        var s = t.Trim();
        if (s.Contains("PRIVATE KEY") || Know.Secret(s)) return true;
        if (Hit(s, "(?i)(api[ _-]?key|access[ _-]?key|secret|token|passw(or)?d|\\bpwd|密码|密碼|密钥|密鑰|秘钥|金鑰|令牌|授权码|授權碼|口令|パスワード)[A-Za-z0-9_]*[\"']?\\s*(=|:|：|是|为)\\s*\\S{6,}"))
            return true;
        if (Hit(s, "(?i)(passw(or)?d|\\bpwd|密码|密碼|口令|パスワード)\\s+(?=[!-~]*[0-9])(?=[!-~]*[a-z])[!-~]{6,}")
            || Hit(s, "://[^/\\s:@]+:[^/\\s@]+@")
            || Hit(s, "(?<![A-Za-z0-9/+=._-])(?=[A-Za-z0-9/+]*[0-9])(?=[A-Za-z0-9/+]*[A-Z])(?=[A-Za-z0-9/+]*[a-z])[A-Za-z0-9+][A-Za-z0-9/+]{39}(?![A-Za-z0-9/+=._-])"))
            return true;
        foreach (var x in s.Split(new[] { ' ', '\n', '\t', '"', '\'', '=', ',', ';', '\r' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (Hit(x, "^(sk-|sk_|pk_|rk_|ghp_|gho_|github_pat_|xox[a-z]-|AKIA|AIza|hf_|eyJ|glpat-|Bearer)") && x.Length > 12) return true;
            if (x.Length >= 24 && !x.Contains('/') && !x.Contains('.') && Hit(x, "^[A-Za-z0-9_\\-+]+$") && Hit(x, "[0-9]") && Hit(x, "[A-Za-z]"))
                return true;
        }
        return Hit(s, "^[a-z]{4}-[a-z]{4}-[a-z]{4}-[a-z]{4}$");
    }

    static bool Secret(string t)
    {
        var s = t.Trim();
        if (IdCard(s) || Bank(s)) return true;
        return Regex.Split(s, "[^0-9Xx]+").Any(p => IdCard(p) || p.Length > 14 && Bank(p)) || Spaced(s);
    }

    static bool IdCard(string s)
    {
        if (!Hit(s, "^[1-9][0-9]{5}(19|20)[0-9]{9}[0-9X]$")) return false;
        int[] w = { 7, 9, 10, 5, 8, 4, 2, 1, 6, 3, 7, 9, 10, 5, 8, 4, 2 };
        var d = s.ToUpperInvariant();
        int k = 0;
        for (int i = 0; i < 17; i++) k += w[i] * (d[i] - '0');
        return "10X98765432"[k % 11] == d[17];
    }

    static bool Bank(string s0)
    {
        var d = s0.Replace(" ", "").Replace("-", "");
        if (!Hit(d, "^[3-6][0-9]{14,18}$")) return false;
        int n = 0;
        for (int i = 0; i < d.Length; i++)
        {
            int v = d[d.Length - 1 - i] - '0';
            if (i % 2 == 1) { v *= 2; if (v > 9) v -= 9; }
            n += v;
        }
        return n % 10 == 0;
    }

    static bool Spaced(string s) =>
        Regex.Matches(s, "(?<![0-9])(?:[0-9]{4}([ -])[0-9]{4}\\1[0-9]{4}\\1[0-9]{3,7}|3[47][0-9]{2}[ -][0-9]{6}[ -][0-9]{5})(?![0-9])")
            .Any(m => Bank(m.Value));

    static readonly string BoxPath = Path.Combine(Settings.Dir, "slips.box");

    public static void Save(IEnumerable<Slip> L, bool on)
    {
        try
        {
            var keep = L.Where(s => s.Kind != "key").ToList();
            if (!on || keep.Count == 0)
            {
                if (File.Exists(BoxPath)) File.Delete(BoxPath);
                return;
            }
            var raw = JsonSerializer.SerializeToUtf8Bytes(keep);
            var enc = ProtectedData.Protect(raw, Encoding.UTF8.GetBytes("Sill.slips"), DataProtectionScope.CurrentUser);
            Directory.CreateDirectory(Settings.Dir);
            var tmp = BoxPath + ".tmp";
            File.WriteAllBytes(tmp, enc);
            File.Move(tmp, BoxPath, true);
        }
        catch (Exception x) { Log.W("slips save failed: " + x.GetType().Name); }
    }

    public static List<Slip> Load()
    {
        try
        {
            if (!File.Exists(BoxPath)) return new();
            var raw = ProtectedData.Unprotect(File.ReadAllBytes(BoxPath), Encoding.UTF8.GetBytes("Sill.slips"), DataProtectionScope.CurrentUser);
            return JsonSerializer.Deserialize<List<Slip>>(raw) ?? new();
        }
        catch (Exception x)
        {
            Log.W("slips load failed: " + x.GetType().Name);
            return new();
        }
    }
}

static class Icons
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SHFILEINFO
    {
        public IntPtr hIcon; public int iIcon; public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SHGetFileInfo(string path, uint attr, ref SHFILEINFO sfi, uint size, uint flags);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

    static readonly Dictionary<string, string> cache = new(StringComparer.OrdinalIgnoreCase);

    public static string OfFile(string path)
    {
        var key = Directory.Exists(path) ? "<dir>" : Path.GetExtension(path) is ".exe" or ".lnk" or ".ico" ? path : Path.GetExtension(path);
        if (cache.TryGetValue(key, out var v)) return v;
        v = "";
        try
        {
            var i = new SHFILEINFO();
            if (SHGetFileInfo(path, 0, ref i, (uint)Marshal.SizeOf<SHFILEINFO>(), 0x100 | 0x0 ) != IntPtr.Zero && i.hIcon != IntPtr.Zero)
            {
                using var ic = SD.Icon.FromHandle(i.hIcon);
                using var b = ic.ToBitmap();
                using var m = new MemoryStream();
                b.Save(m, SD.Imaging.ImageFormat.Png);
                v = Convert.ToBase64String(m.ToArray());
                DestroyIcon(i.hIcon);
            }
        }
        catch { }
        cache[key] = v;
        return v;
    }

    public static (string name, string path) FrontApp()
    {
        try
        {
            var pid = WinList.ForegroundPid();
            if (pid == 0 || pid == Environment.ProcessId) return ("", "");
            using var p = Process.GetProcessById((int)pid);
            string path = "";
            try { path = p.MainModule?.FileName ?? ""; } catch { }
            string name = p.ProcessName;
            if (path.Length > 0)
            {
                var d = FileVersionInfo.GetVersionInfo(path).FileDescription;
                if (!string.IsNullOrWhiteSpace(d)) name = d!;
            }
            return (name, path);
        }
        catch { return ("", ""); }
    }
}
