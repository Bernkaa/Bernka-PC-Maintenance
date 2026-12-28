// Copyright (c) 2026 Alvian William Yudhistira
// SPDX-License-Identifier: MIT
//! The watchdog of the copy in a Store package. Uninstalling ends every
//! process of the package at once, a usual watchdog too, and Windows' taskbar
//! would stay hidden. This one runs outside the package, so it outlives it for
//! the moment it needs. Windows counts every program in the package's folder
//! as a part of it, so it runs from a copy in the app's data folder, which
//! Windows removes with the app.

use std::path::{Path, PathBuf};

use windows::Win32::Foundation::{CloseHandle, HANDLE};
use windows::Win32::System::Threading::{
    CREATE_NO_WINDOW, CreateProcessW, DeleteProcThreadAttributeList, EXTENDED_STARTUPINFO_PRESENT, INFINITE, InitializeProcThreadAttributeList, LPPROC_THREAD_ATTRIBUTE_LIST,
    OpenProcess, PROCESS_INFORMATION, PROCESS_SYNCHRONIZE, STARTUPINFOEXW, TerminateProcess, UpdateProcThreadAttribute, WaitForSingleObject,
};
use windows::Win32::UI::WindowsAndMessaging::{GetSystemMetrics, SM_SHUTTINGDOWN};
use windows::core::{HSTRING, PWSTR};

use super::explorer::{self, Marker};
use crate::log;

/// PROC_THREAD_ATTRIBUTE_DESKTOP_APP_POLICY and
/// PROCESS_CREATION_DESKTOP_APP_BREAKAWAY_OVERRIDE of winbase.h.
const POLICY: usize = 0x20012;
const OUTSIDE: u32 = 4;

/// The pid after `--watchdog`, when this run is a watchdog.
pub fn watchdog_pid(args: &[String]) -> Option<u32> {
    let i = args.iter().position(|a| a == "--watchdog")?;
    args.get(i + 1)?.parse().ok()
}

/// A running watchdog; dropping it ends it.
pub struct Watchdog(HANDLE);

impl Drop for Watchdog {
    fn drop(&mut self) {
        unsafe {
            let _ = TerminateProcess(self.0, 0);
            WaitForSingleObject(self.0, 2000);
            let _ = CloseHandle(self.0);
        }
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

/// Starts a watchdog for this process, outside the package if Windows lets it.
pub fn spawn() -> Result<Watchdog, String> {
    let exe = std::env::current_exe().map_err(|e| e.to_string())?;
    let autohide = explorer::read_marker().map_or_else(|| explorer::explorer_main_tray().is_some_and(explorer::autohide_on), |m| m.autohide_was);
    let args = format!("--watchdog {} {}", std::process::id(), u8::from(autohide));
    let outside = copy_of(&exe).map_err(|e| e.to_string()).and_then(|c| start(&c, &args, true).map_err(|e| e.to_string()));
    outside
        .or_else(|e| {
            log::debug(&format!("watchdog: not outside the package: {e}"));
            start(&exe, &args, false).map_err(|e| e.to_string())
        })
        .map(Watchdog)
        .map_err(|e| format!("watchdog failed to start: {e}"))
}

fn start(exe: &Path, args: &str, outside: bool) -> windows::core::Result<HANDLE> {
    let mut line: Vec<u16> = format!("\"{}\" {args}", exe.display()).encode_utf16().chain([0]).collect();
    unsafe {
        let mut size = 0usize;
        let _ = InitializeProcThreadAttributeList(None, 1, None, &mut size);
        let mut room = vec![0usize; size.div_ceil(size_of::<usize>()).max(1)];
        let list = LPPROC_THREAD_ATTRIBUTE_LIST(room.as_mut_ptr().cast());
        InitializeProcThreadAttributeList(Some(list), 1, None, &mut size)?;
        let mut done = Ok(());
        if outside {
            done = UpdateProcThreadAttribute(list, 0, POLICY, Some((&raw const OUTSIDE_VALUE).cast()), size_of::<u32>(), None, None);
        }
        let mut how = STARTUPINFOEXW::default();
        how.StartupInfo.cb = size_of::<STARTUPINFOEXW>() as u32;
        how.lpAttributeList = list;
        let mut made = PROCESS_INFORMATION::default();
        if done.is_ok() {
            done = CreateProcessW(
                &HSTRING::from(exe.as_os_str()),
                Some(PWSTR(line.as_mut_ptr())),
                None,
                None,
                false,
                EXTENDED_STARTUPINFO_PRESENT | CREATE_NO_WINDOW,
                None,
                // Not the package's folder, which would be held open.
                &HSTRING::from(std::env::temp_dir().as_os_str()),
                (&raw const how).cast(),
                &mut made,
            );
        }
        DeleteProcThreadAttributeList(list);
        done?;
        let _ = CloseHandle(made.hThread);
        Ok(made.hProcess)
    }
}

static OUTSIDE_VALUE: u32 = OUTSIDE;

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
