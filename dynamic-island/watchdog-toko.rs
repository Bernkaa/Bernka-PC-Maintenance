// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
//! The watchdog of the copy in a Store package. Uninstalling ends every
//! process of the package at once, a usual watchdog too, and Windows' taskbar
//! would stay hidden. This one runs outside the package, so it outlives it for
//! the moment it needs. Windows counts every program in the package's folder
//! as a part of it, so it runs from a copy in the app's data folder, which
//! Windows removes with the app.

use std::path::{Path, PathBuf};
use std::process::{Child, Command};

use windows::Win32::Foundation::CloseHandle;
use windows::Win32::System::Threading::{INFINITE, OpenProcess, PROCESS_SYNCHRONIZE, WaitForSingleObject};
use windows::Win32::UI::WindowsAndMessaging::{GetSystemMetrics, SM_SHUTTINGDOWN};

use super::explorer::{self, Marker};
use crate::log;

/// The pid after `--watchdog`, when this run is a watchdog.
pub fn watchdog_pid(args: &[String]) -> Option<u32> {
    let i = args.iter().position(|a| a == "--watchdog")?;
    args.get(i + 1)?.parse().ok()
}

/// A running watchdog; dropping it ends it.
pub struct Watchdog(Child);

impl Drop for Watchdog {
    fn drop(&mut self) {
        let _ = self.0.kill();
        let _ = self.0.wait();
    }
}

/// The copy it runs from, written again when the app has a new version.
fn copy_of(exe: &Path) -> std::io::Result<PathBuf> {
    let to = crate::config::data_dir().join("BernkaTaskbar.exe");
    let same = std::fs::metadata(&to).is_ok_and(|t| std::fs::metadata(exe).is_ok_and(|e| e.len() == t.len()));
    if !same || std::fs::read(&to)? != std::fs::read(exe)? {
        std::fs::write(&to, std::fs::read(exe)?)?;
    }
    Ok(to)
}

/// Starts a watchdog for this process.
pub fn spawn() -> Result<Watchdog, String> {
    let exe = std::env::current_exe().map_err(|e| e.to_string())?;
    let autohide = explorer::read_marker().map_or_else(|| explorer::explorer_main_tray().is_some_and(explorer::autohide_on), |m| m.autohide_was);
    // Not in the package's folder, which would be held open.
    let start = |exe: &Path| Command::new(exe).arg("--watchdog").arg(std::process::id().to_string()).arg(if autohide { "1" } else { "0" }).current_dir(std::env::temp_dir()).spawn();
    copy_of(&exe)
        .and_then(|c| start(&c))
        .or_else(|e| {
            log::debug(&format!("watchdog: not outside the package: {e}"));
            start(&exe)
        })
        .map(Watchdog)
        .map_err(|e| format!("watchdog failed to start: {e}"))
}

/// Watchdog mode: wait for `pid` to end, then give Windows' taskbar back if it
/// is still hidden. A clean stop shows it itself and ends this process first.
pub fn run(pid: u32) {
    unsafe {
        if let Ok(h) = OpenProcess(PROCESS_SYNCHRONIZE, false, pid) {
            WaitForSingleObject(h, INFINITE);
            let _ = CloseHandle(h);
        }
        if GetSystemMetrics(SM_SHUTTINGDOWN) != 0 {
            return;
        }
    }
    if !explorer::hidden_tray_rects().is_empty() {
        let autohide_was = std::env::args().next_back().is_some_and(|a| a == "1");
        explorer::restore(&Marker { autohide_was }, &[]);
    }
}
