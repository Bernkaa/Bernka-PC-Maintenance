#!/usr/bin/env python3
# Copyright (c) 2026 Alvian William Yudhistira
# SPDX-License-Identifier: MIT
"""Menyesuaikan kode PixelPerch (MIT, (c) 2026 Rover1218) menjadi mesin Dynamic Island milik Bernka - PC Utility.

ubah.py <folder kode PixelPerch> [toko]

"toko" membuat mesin untuk paket Microsoft Store (cargo build --features store). Di sana namanya Island Mode, karena Dynamic Island merek dagang Apple.

Tiap perubahan memastikan teks lamanya ada tepat satu kali, jadi versi baru PixelPerch yang berbeda akan gagal dibangun, bukan diam-diam salah.
"""
import pathlib, re, shutil, sys
A = pathlib.Path(sys.argv[1]); SINI = pathlib.Path(__file__).parent; TOKO = sys.argv[2:] == ['toko']
NAMA, SEBUTAN = ('Bernka PC Utility', 'Island Mode') if TOKO else ('Bernka - PC Utility', 'Dynamic Island')

def ganti(f, *l):
    p = A / f; s = p.read_text(encoding='utf-8')
    for a, b in l:
        if s.count(a) != 1: raise SystemExit(f'::error::{f}: ada {s.count(a)} kali, seharusnya 1: {a!r}')
        s = s.replace(a, b)
    p.write_text(s, encoding='utf-8', newline='\n')

V = re.search(r'^version = "([\d.]+)"', (A / 'Cargo.toml').read_text(encoding='utf-8'), re.M)[1]

# Identitas di Task Manager dan properti file. Hak cipta pembuat aslinya tetap tercantum.
shutil.copy(SINI.parent / 'app.ico', A / 'res/pixelperch.ico')
(A / 'res/app.rc').write_text(f'''#define RT_MANIFEST 24
1 RT_MANIFEST "app.manifest"
1 ICON "pixelperch.ico"
1 VERSIONINFO
FILEVERSION {V.replace('.', ',')},0
PRODUCTVERSION {V.replace('.', ',')},0
BEGIN
BLOCK "StringFileInfo"
BEGIN
BLOCK "040904B0"
BEGIN
VALUE "FileDescription","{NAMA}"
VALUE "ProductName","{NAMA}"
VALUE "CompanyName","Alvian William Yudhistira"
VALUE "InternalName","BernkaIsland"
VALUE "OriginalFilename","BernkaIsland.exe"
VALUE "Comments","{SEBUTAN}, based on PixelPerch {V} by Rover1218"
VALUE "LegalCopyright","PixelPerch (c) 2026 Rover1218. Changes (c) 2026 Alvian William Yudhistira. MIT License"
VALUE "FileVersion","{V}"
VALUE "ProductVersion","{V}"
END
END
BLOCK "VarFileInfo"
BEGIN
VALUE "Translation",0x409,0x4B0
END
END
''', encoding='ascii', newline='\n')
# Tanpa paket identitas milik PixelPerch, yang membuat Windows menyebutnya PixelPerch
m = A / 'res/app.manifest'; s = m.read_text(encoding='utf-8'); n = [x for x in s.split('\n') if '<msix ' not in x and "package's real name" not in x]
if len(n) != len(s.split('\n')) - 2: raise SystemExit('::error::app.manifest berubah')
m.write_text('\n'.join(n).replace('name="PixelPerch.Personal"', 'name="Bernka.DynamicIsland"'), encoding='utf-8', newline='\n')

# app.rc sudah memuat nama dan versi. Tanpa ini mesin edisi Store dibangun tanpa keduanya.
ganti('build.rs', ('let rc = if store || arm {', 'let rc = if arm {'))
# TaskId di toko/AppxManifest.xml
ganti('src/store.rs', ('const TASK: &str = "PixelPerch";', 'const TASK: &str = "BernkaIsland";'))
# Tidak meminta bintang atau ulasan untuk halaman PixelPerch
ganti('src/rating.rs', ('        let Some(new) = self.kept.used_on(day) else { return false };', '        if crate::store::OURS {\n            return false;\n        }\n        let Some(new) = self.kept.used_on(day) else { return false };'))
if TOKO:
    # Taskbar harus kembali walau paketnya dihapus selagi dock menyala
    shutil.copy(SINI / 'watchdog-toko.rs', A / 'src/taskbar/watchdog.rs'); ganti('src/taskbar/explorer.rs', ('\nfn autohide_on(', '\npub fn autohide_on('))
    # Hanya hidup bila aplikasinya sudah menulis pengaturan, yaitu setelah pengguna mengaktifkannya. Windows bisa membuka ulang program setelah paket dipasang lagi.
    ganti('src/main.rs', ("    // The words' language, for the setup window too.\n", "    if store::STORE && !config::config_path().exists() {\n        return Ok(());\n    }\n    // The words' language, for the setup window too.\n"))
ganti('src/autostart.rs', ('const VALUE: PCWSTR = w!("PixelPerch");', 'const VALUE: PCWSTR = w!("Bernka Dynamic Island");'))
ganti('src/taskmgr/calc.rs', ('const PROTECTED: [&str; 13]', 'const PROTECTED: [&str; 15]'), ('    "pixelperch.exe",\n', '    "pixelperch.exe",\n    "bernkaisland.exe",\n    "bernkapc.exe",\n'))
# Ikon di dekat jam mati sejak awal. Menunya tetap ada lewat klik kanan pada pulau atau dock.
s = (A / 'src/config/mod.rs').read_text(encoding='utf-8'); a = 'updates: true, show_tray_icon: true,'
if s.count(a) != 1: raise SystemExit('::error::bawaan show_tray_icon berubah')
(A / 'src/config/mod.rs').write_text(s.replace(a, 'updates: false, show_tray_icon: false,'), encoding='utf-8', newline='\n')
# Diperbarui bersama Bernka, bukan dari rilis PixelPerch
p = A / 'src/update/mod.rs'; s = p.read_text(encoding='utf-8')
if s.count('    if STORE {') != 3: raise SystemExit('::error::update/mod.rs berubah')
p.write_text(s.replace('    if STORE {', '    if STORE || OURS {').replace('use crate::store::STORE;', 'use crate::store::{OURS, STORE};'), encoding='utf-8', newline='\n')
ganti('src/store.rs', ('pub const STORE: bool = cfg!(feature = "store");', 'pub const STORE: bool = cfg!(feature = "store");\n/// Built as a part of Bernka - PC Utility, which brings the updates.\npub const OURS: bool = true;'))
ganti('src/settings/window.rs',
    ('Status::Unknown if crate::store::STORE => check(tr("Updates come from the Microsoft Store")),', f'Status::Unknown if crate::store::OURS => check(tr("Updates come with {NAMA}")),'),
    ('fn update_buttons(status: &Status) -> [(&\'static str, Hit); 5] {', 'fn update_buttons(status: &Status) -> [(&\'static str, Hit); 1] {'),
    ('    let (_, label, hit) = update_words(status);\n    [(label, hit), (tr("What\'s new"), Hit::WhatsNew), (tr("Project page"), Hit::Project), ("YouTube", Hit::Channel), (tr("Support PixelPerch"), Hit::Support)]', '    let _ = update_words(status);\n    [("PixelPerch by Rover1218 (MIT)", Hit::Project)]'),
    ('view: View { pages: pages(), page: 0,', 'view: View { pages: pages().into_iter().filter(|p| p.title != "Notifications").collect(), page: 0,'),
    ('if let Some(r) = support_spot(h, self.pages.len()) {', 'if let Some(r) = support_spot(h, self.pages.len()).filter(|_| !crate::store::OURS) {'))
ganti('src/settings/model.rs', ('row(k!("Look for updates"), k!("On GitHub, every hour; they are installed when you say so"), toggle("general", "updates", |c| c.general.updates)),', ''))
# Tab notifikasi butuh paket identitas PixelPerch
ganti('src/app.rs', ('.filter(|id| !(windows_quick && *id == PanelId::Controls))', '.filter(|id| *id != PanelId::Notifications && !(windows_quick && *id == PanelId::Controls))'))

# Dua bahasa: Inggris dan Indonesia (id.txt), dengan bawaan Indonesia. Terjemahan lain dari PixelPerch tidak ditampilkan.
(A / 'src/i18n/lang/id.txt').write_text((SINI / 'id.txt').read_text(encoding='utf-8').replace('Bernka - PC Utility', NAMA), encoding='utf-8', newline='\n')
ganti('src/i18n/mod.rs',
    ('pub enum Lang {\n    En,\n', 'pub enum Lang {\n    En,\n    Id,\n'),
    ('pub const ALL: [Lang; 14] = [Lang::En, Lang::PtBr, Lang::ZhCn, Lang::ZhTw, Lang::Es, Lang::Fr, Lang::De, Lang::Hi, Lang::Ja, Lang::Ko, Lang::Ru, Lang::Vi, Lang::Tr, Lang::He];', '/// In the order of the enum, as `from_u8` counts on it.\n    pub const ALL: [Lang; 2] = [Lang::En, Lang::Id];'),
    ('            Lang::En => "en",\n', '            Lang::En => "en",\n            Lang::Id => "id",\n'),
    ('            Lang::En => "English",\n', '            Lang::En => "English",\n            Lang::Id => "Bahasa Indonesia",\n'),
    ('            Lang::En => "en-us",\n', '            Lang::En => "en-us",\n            Lang::Id => "id-ID",\n'),
    ('            Lang::En => return "",\n', '            Lang::En => return "",\n            Lang::Id => include_bytes!(concat!(env!("OUT_DIR"), "/id.packed")),\n'),
    ('        "en" => Lang::En,\n', '        "en" => Lang::En,\n        "id" | "in" => Lang::Id,\n'))
ganti('src/config/mod.rs', ('language: crate::i18n::SYSTEM.to_string(),', 'language: "id".to_string(),'))

# Nama yang terlihat pengguna. Nama kelas jendela, kunci, dan format data dibiarkan.
lewati = {'src/net.rs', 'src/store.rs', 'src/autostart.rs', 'src/setup/identity.rs', 'src/update/offer.rs', 'src/i18n/keys.rs'}; jml = 0
for f in sorted((A / 'src').rglob('*.rs')):
    r = f.relative_to(A).as_posix()
    if r in lewati: continue
    s = f.read_text(encoding='utf-8')
    b = re.sub(r'"(?:[^"\\\n]|\\.)*"', lambda m: m[0] if 'by Rover1218' in m[0] else re.sub(r"(?<!/)PixelPerch(?=[ '\"])", SEBUTAN, m[0]).replace('Dynamic Island', SEBUTAN), s)
    if b != s: jml += 1; f.write_text(b, encoding='utf-8', newline='\n')
for f in (A / 'src/i18n/lang').glob('*.txt'): f.write_text(f.read_text(encoding='utf-8').replace('PixelPerch', SEBUTAN).replace('Dynamic Island', SEBUTAN), encoding='utf-8', newline='\n')
if jml < 8: raise SystemExit(f'::error::hanya {jml} file yang namanya terganti')
print(f'PixelPerch {V} disesuaikan untuk {NAMA}, nama terganti di {jml} file')
