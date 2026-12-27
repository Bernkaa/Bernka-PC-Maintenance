using static Bahasa;
// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// Setelan grafis game Unreal Engine 4 dan 5. Berkasnya (GameUserSettings.ini) sama dengan yang ditulis menu grafis game itu sendiri.
// Engine.ini, file game, dan proses game tidak disentuh. Kualitas hanya pernah diturunkan, dan nilai aslinya dicatat.
class UeGame
{
    public GameEntry G; public string Ini; public Dictionary<string, string> Now = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public string Level { get { List<string> b; return Config.Cur.Grafis.TryGetValue(Ini, out b) && b.Count > 0 ? b[0] : ""; } }
}

static class Unreal
{
    static readonly Regex Sub = new Regex(@"^(WindowsNoEditor|WindowsClient|Windows|WinGDK)$", RegexOptions.IgnoreCase), Line = new Regex(@"^(\s*)(sg\.\w+|FrameRateLimit|bUseVSync)(\s*=\s*)([^\r]*?)(\s*)$", RegexOptions.IgnoreCase);
    static double Num(string s) { double v; return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : double.NaN; }

    // Nama proyek Unreal di folder game: folder yang berisi Binaries\Win64 dan Content
    static IEnumerable<string> Projects(string root)
    {
        var l = new List<string>(); Action<string, int> cari = null; cari = (d, n) =>
        {
            try
            {
                if (Directory.Exists(Path.Combine(d, @"Binaries\Win64")) && Directory.Exists(Path.Combine(d, "Content"))) { l.Add(Path.GetFileName(d.TrimEnd('\\'))); foreach (var x in Directory.GetFiles(Path.Combine(d, @"Binaries\Win64"), "*-Shipping.exe")) l.Add(Regex.Replace(Path.GetFileName(x), @"-(Win64|WinGDK)-Shipping\.exe$", "", RegexOptions.IgnoreCase)); return; }
                if (n < 2) foreach (var x in Directory.GetDirectories(d)) if (!Path.GetFileName(x).Equals("Engine", StringComparison.OrdinalIgnoreCase)) cari(x, n + 1);
            }
            catch { }
        };
        cari(root, 0); return l.Where(x => x != "" && x.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && x.Trim('.') != "").Distinct(StringComparer.OrdinalIgnoreCase);
    }
    public static UeGame Find(GameEntry g, string local = null)
    {
        var root = Muat.RootOf(g); if (root == null) return null; var c = new List<FileInfo>();
        foreach (var p in Projects(root)) foreach (var b in new[] { Path.Combine(local ?? Sys.Local, p), Path.Combine(root, p) }) try
        {
            var d = Path.Combine(b, @"Saved\Config"); if (Directory.Exists(d)) foreach (var x in Directory.GetDirectories(d).Where(x => Sub.IsMatch(Path.GetFileName(x)))) { var f = new FileInfo(Path.Combine(x, "GameUserSettings.ini")); if (f.Exists && f.Length < 1 << 20 && (f.Attributes & FileAttributes.ReparsePoint) == 0) c.Add(f); }
        }
        catch { }
        var ini = c.OrderByDescending(x => x.LastWriteTimeUtc).FirstOrDefault(); if (ini == null) return null; var u = new UeGame { G = g, Ini = ini.FullName }; try { u.Now = Read(File.ReadAllText(u.Ini)); } catch { return null; } return u.Now.Keys.Any(k => k.StartsWith("sg.", StringComparison.OrdinalIgnoreCase)) ? u : null;
    }
    public static List<UeGame> All() { return GameList.Active().Select(g => Find(g)).Where(x => x != null).GroupBy(x => x.Ini, StringComparer.OrdinalIgnoreCase).Select(x => x.First()).ToList(); }
    public static Dictionary<string, string> Read(string t) { var r = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var l in t.Split('\n')) { var m = Line.Match(l.TrimEnd('\r')); if (m.Success) r[m.Groups[2].Value] = m.Groups[4].Value; } return r; }

    // Batas atas tiap setelan. Bayangan, efek, dan pencahayaan paling berat; tekstur dibiarkan karena bebannya ada di memori grafis.
    static readonly Dictionary<string, int[]> Caps = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase)
    {
        { "sg.ShadowQuality", new[] { 1, 0 } }, { "sg.EffectsQuality", new[] { 1, 0 } }, { "sg.PostProcessQuality", new[] { 1, 0 } }, { "sg.FoliageQuality", new[] { 1, 0 } }, { "sg.GlobalIlluminationQuality", new[] { 1, 0 } },
        { "sg.ReflectionQuality", new[] { 1, 0 } }, { "sg.ShadingQuality", new[] { 1, 0 } }, { "sg.ViewDistanceQuality", new[] { 2, 1 } }, { "sg.AntiAliasingQuality", new[] { 2, 1 } }
    };
    // Nilai baru untuk sebuah tingkat. gpuFull = pengukuran menunjukkan kartu grafis yang menahan FPS, jadi resolusi render ikut diturunkan.
    public static Dictionary<string, string> Target(Dictionary<string, string> now, string level, int hz, bool gpuFull, bool vramFull)
    {
        int i = level == "tertinggi" ? 1 : 0; var r = new Dictionary<string, string>(); foreach (var c in Caps) { string v; if (now.TryGetValue(c.Key, out v) && Num(v) > c.Value[i]) r[c.Key] = c.Value[i].ToString(); }
        string q; if (gpuFull && now.TryGetValue("sg.ResolutionQuality", out q) && Num(q) > (i == 1 ? 75 : 85)) r["sg.ResolutionQuality"] = i == 1 ? "75.000000" : "85.000000"; if (vramFull && now.TryGetValue("sg.TextureQuality", out q) && Num(q) > 1) r["sg.TextureQuality"] = "1";
        if (now.TryGetValue("FrameRateLimit", out q) && Num(q) > 0 && Num(q) < hz - 1) r["FrameRateLimit"] = hz + ".000000"; if (i == 1 && now.TryGetValue("bUseVSync", out q) && q.Equals("True", StringComparison.OrdinalIgnoreCase)) r["bUseVSync"] = "False"; return r;
    }
    public static string Write(string t, Dictionary<string, string> set)
    {
        var l = t.Split('\n'); for (int i = 0; i < l.Length; i++) { bool cr = l[i].EndsWith("\r"); var m = Line.Match(l[i].TrimEnd('\r')); string v; if (m.Success && set.TryGetValue(m.Groups[2].Value, out v)) l[i] = m.Groups[1].Value + m.Groups[2].Value + m.Groups[3].Value + v + m.Groups[5].Value + (cr ? "\r" : ""); } return string.Join("\n", l);
    }
    // Ditulis di tempat, dengan pengodean yang sama, supaya izin file dan formatnya tidak berubah
    static void Save(string f, Dictionary<string, string> set)
    {
        if ((File.GetAttributes(f) & (FileAttributes.ReadOnly | FileAttributes.ReparsePoint)) != 0) throw new Exception(Tr("Berkas setelan game ini dikunci hanya-baca, jadi tidak diubah."));
        string t; Encoding e; using (var r = new StreamReader(f, new UTF8Encoding(false), true)) { t = r.ReadToEnd(); e = r.CurrentEncoding; } var b = File.ReadAllBytes(f); if (e is UTF8Encoding) e = new UTF8Encoding(b.Length > 2 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF);
        var n = Write(t, set); if (n == t) return; var bak = Path.Combine(Config.Dir, "cadangan"); Directory.CreateDirectory(bak); File.WriteAllBytes(Path.Combine(bak, "GameUserSettings-" + Math.Abs(f.ToLowerInvariant().GetHashCode()) + ".ini"), b);
        var o = e.GetPreamble().Concat(e.GetBytes(n)).ToArray(); using (var s = new FileStream(f, FileMode.Open, FileAccess.Write, FileShare.Read)) { s.SetLength(0); s.Write(o, 0, o.Length); }
    }
    static bool Same(string a, string b) { double x = Num(a), y = Num(b); return double.IsNaN(x) || double.IsNaN(y) ? string.Equals(a, b, StringComparison.OrdinalIgnoreCase) : Math.Abs(x - y) < .01; }

    // level: "" = asli, "seimbang", "tertinggi"
    public static void Apply(UeGame u, string level, int hz, bool gpuFull, bool vramFull)
    {
        if (GameList.Running().ContainsKey(u.G.Name)) throw new Exception(Tr("Tutup dulu gamenya, karena game menulis ulang setelannya saat ditutup.")); var c = Config.Cur; var now = Read(File.ReadAllText(u.Ini)); List<string> b; var back = new Dictionary<string, string>();
        // Kembali ke asli dulu. Nilai yang sudah diubah orangnya sendiri di menu game dibiarkan.
        if (c.Grafis.TryGetValue(u.Ini, out b)) { foreach (var x in b.Skip(1)) { var p = x.Split('|'); string v; if (p.Length == 3 && now.TryGetValue(p[0], out v) && Same(v, p[2])) { back[p[0]] = p[1]; now[p[0]] = p[1]; } } }
        var set = level == "" ? new Dictionary<string, string>() : Target(now, level, hz, gpuFull, vramFull); var all = new Dictionary<string, string>(back, StringComparer.OrdinalIgnoreCase); foreach (var x in set) all[x.Key] = x.Value; Save(u.Ini, all);
        if (level == "") c.Grafis.Remove(u.Ini); else c.Grafis[u.Ini] = new[] { level }.Concat(set.Select(x => x.Key + "|" + now[x.Key] + "|" + x.Value)).ToList(); c.GrafisSejak[u.G.Name] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ") + "|" + level; Config.Save();
        Log.Write("Grafis " + u.G.Name + ": " + (level == "" ? "asli" : level) + " (" + string.Join(", ", all.Select(x => x.Key + "=" + x.Value)) + ")"); u.Now = Read(File.ReadAllText(u.Ini));
    }
    public static string LevelOf(string game) { string v; return Config.Cur.GrafisSejak.TryGetValue(game, out v) && v.Contains("|") ? v.Substring(v.IndexOf('|') + 1) : ""; }
    public static string Since(string game) { string v; return Config.Cur.GrafisSejak.TryGetValue(game, out v) ? v.Split('|')[0] : ""; }
    // Game yang menimpa balik setelannya: berapa nilai yang masih bertahan
    public static bool Rejected(UeGame u) { List<string> b; if (!Config.Cur.Grafis.TryGetValue(u.Ini, out b) || b.Count < 2) return false; int kept = b.Skip(1).Count(x => { var p = x.Split('|'); string v; return p.Length == 3 && u.Now.TryGetValue(p[0], out v) && Same(v, p[2]); }); return kept * 2 < b.Count - 1; }
}
