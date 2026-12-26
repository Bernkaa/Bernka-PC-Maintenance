// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

// Satu game: ditambahkan sendiri (Exe) atau ditemukan dari Steam (Folder)
class GameEntry { public string Name, Exe, Folder, Id; public bool Ignored; public bool Steam { get { return Folder != null; } } }

static class SteamLib
{
    static string Unescape(string s) { return s.Replace("\\\\", "\\").Replace("\\\"", "\""); }
    static string Val(string text, string key) { var m = Regex.Match(text, "\"" + key + "\"\\s+\"((?:\\\\.|[^\"\\\\])*)\"", RegexOptions.IgnoreCase); return m.Success ? Unescape(m.Groups[1].Value) : ""; }
    public static string Root()
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")) { var p = k == null ? null : k.GetValue("SteamPath") as string; if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) return p.Replace('/', '\\'); } } catch { }
        try { using (var r = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32)) using (var k = r.OpenSubKey(@"SOFTWARE\Valve\Steam")) { var p = k == null ? null : k.GetValue("InstallPath") as string; if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) return p; } } catch { }
        return null;
    }
    // Membaca daftar pustaka dan manifes yang ditulis Steam. Hanya membaca, tidak menyentuh akun atau file game.
    public static List<GameEntry> Scan(string root)
    {
        var l = new List<GameEntry>(); if (root == null) return l; var libs = new List<string> { root };
        foreach (var f in new[] { @"steamapps\libraryfolders.vdf", @"config\libraryfolders.vdf" }) try { var p = Path.Combine(root, f); if (File.Exists(p)) foreach (Match m in Regex.Matches(File.ReadAllText(p, Encoding.UTF8), "\"path\"\\s+\"((?:\\\\.|[^\"\\\\])*)\"")) libs.Add(Unescape(m.Groups[1].Value)); } catch { }
        foreach (var lib in libs.Select(x => x.TrimEnd('\\')).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            string[] files; try { var d = Path.Combine(lib, "steamapps"); if (!Directory.Exists(d)) continue; files = Directory.GetFiles(d, "appmanifest_*.acf"); } catch { continue; }
            foreach (var f in files) try
            {
                var t = File.ReadAllText(f, Encoding.UTF8); string id = Val(t, "appid"), name = Val(t, "name"), dir = Val(t, "installdir"); int st; int.TryParse(Val(t, "StateFlags"), out st);
                if (id == "" || name == "" || dir == "" || dir.IndexOfAny(new[] { '\\', '/', ':' }) >= 0 || dir.Contains("..") || (st & 4) == 0) continue;   // belum selesai terpasang
                if (id == "228980" || Regex.IsMatch(name, @"^(Steamworks |Proton |Steam Linux Runtime|SteamVR|(Wallpaper Engine|Blender|OBS Studio|Soundpad|Lossless Scaling|Borderless Gaming)\b)", RegexOptions.IgnoreCase)) continue;   // alat dan aplikasi, bukan game
                var folder = Path.Combine(lib, @"steamapps\common", dir); if (Directory.Exists(folder)) l.Add(new GameEntry { Id = id, Name = name, Folder = folder.TrimEnd('\\') + "\\" });
            }
            catch { }
        }
        return l.GroupBy(x => x.Id).Select(g => g.First()).OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
}

static class GameList
{
    [DllImport("kernel32")] static extern IntPtr OpenProcess(int a, bool i, int pid);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int f, StringBuilder b, ref int n);
    static volatile List<GameEntry> steam = new List<GameEntry>();
    public static void Refresh(string root = null) { steam = SteamLib.Scan(root ?? SteamLib.Root()); }
    static bool Under(string exe, string folder) { return exe.StartsWith(folder, StringComparison.OrdinalIgnoreCase); }

    // Semua game untuk ditampilkan. Game yang ditambahkan sendiri tetapi berada di folder Steam cukup muncul sekali.
    public static List<GameEntry> All()
    {
        var c = Config.Cur; var st = c.SteamGames ? steam : new List<GameEntry>(); foreach (var s in st) s.Ignored = c.SteamOff.Contains(s.Id);
        var own = c.Games.Where(g => !st.Any(s => !s.Ignored && Under(g, s.Folder))).Select(g => new GameEntry { Name = Path.GetFileNameWithoutExtension(g), Exe = g }); return own.Concat(st.Where(s => !s.Ignored)).Concat(st.Where(s => s.Ignored)).ToList();
    }
    public static List<GameEntry> Active() { return All().Where(x => !x.Ignored).ToList(); }

    // Program pendamping di folder game: tidak dianggap sebagai game yang sedang berjalan
    static readonly Regex helper = new Regex(@"crash|report|redist|setup|install|unins|update|launcher|easyanticheat|^eac|beservice|battleye|cefprocess|cefsharp|webhelper|subprocess", RegexOptions.IgnoreCase);
    static readonly Dictionary<int, KeyValuePair<string, string>> paths = new Dictionary<int, KeyValuePair<string, string>>();
    static string PathOf(int pid, string name)
    {
        KeyValuePair<string, string> v; if (paths.TryGetValue(pid, out v) && v.Key == name) return v.Value; string s = "";
        var h = OpenProcess(0x1000, false, pid); if (h != IntPtr.Zero) { var b = new StringBuilder(1024); int n = b.Capacity; if (QueryFullProcessImageName(h, 0, b, ref n)) s = b.ToString(); CloseHandle(h); }
        paths[pid] = new KeyValuePair<string, string>(name, s); return s;
    }
    // Game yang sedang berjalan beserta nomor prosesnya. Lokasi tiap proses hanya ditanyakan sekali, jadi pengecekan berkalanya ringan.
    public static Dictionary<string, List<int>> Running()
    {
        var r = new Dictionary<string, List<int>>(); var l = Active(); if (l.Count == 0) return r; var seen = new HashSet<int>(); bool any = l.Any(x => x.Steam);
        // Unreal Engine: .exe di folder utama hanya pembuka, sedangkan gamenya berjalan dari ...\Binaries\Win64
        var own = l.Where(x => !x.Steam).Select(x => new KeyValuePair<GameEntry, string>(x, Muat.RootOf(x))).Where(x => x.Value != null).ToList(); any |= own.Count > 0;
        lock (paths)
        {
            foreach (var p in Process.GetProcesses()) using (p)
            {
                string n; int id; try { n = p.ProcessName; id = p.Id; } catch { continue; } if (id <= 4) continue; seen.Add(id);
                var g = l.FirstOrDefault(x => !x.Steam && x.Name.Equals(n, StringComparison.OrdinalIgnoreCase)); if (g == null && any && !helper.IsMatch(n)) { var f = PathOf(id, n); if (f != "") g = l.FirstOrDefault(x => x.Steam && Under(f, x.Folder)) ?? (f.IndexOf(@"\Binaries\Win", StringComparison.OrdinalIgnoreCase) > 0 ? own.Where(x => Under(f, x.Value)).OrderByDescending(x => x.Value.Length).Select(x => x.Key).FirstOrDefault() : null); }
                if (g != null) { List<int> v; if (!r.TryGetValue(g.Name, out v)) r[g.Name] = v = new List<int>(); v.Add(id); }
            }
            foreach (var k in paths.Keys.Where(k => !seen.Contains(k)).ToList()) paths.Remove(k);
        }
        return r;
    }
}
