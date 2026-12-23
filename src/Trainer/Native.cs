using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace MarchenTrainer
{
    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct PROCESSENTRY32W
        {
            public uint dwSize;
            public uint cntUsage;
            public uint th32ProcessID;
            public IntPtr th32DefaultHeapID;
            public uint th32ModuleID;
            public uint cntThreads;
            public uint th32ParentProcessID;
            public int pcPriClassBase;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szExeFile;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool Process32FirstW(IntPtr snapshot, ref PROCESSENTRY32W entry);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool Process32NextW(IntPtr snapshot, ref PROCESSENTRY32W entry);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowW(string className, string windowName);
        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")]
        static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowTextW(IntPtr hwnd, StringBuilder text, int maxCount);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool SetWindowTextW(IntPtr hwnd, string text);
        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")]
        static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
        delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

        public static void BeginDrag(IntPtr hwnd)
        {
            try
            {
                ReleaseCapture();
                SendMessage(hwnd, 0xA1, new IntPtr(2), IntPtr.Zero);
            }
            catch { }
        }

        public static void SetRedraw(IntPtr hwnd, bool enabled)
        {
            try { SendMessage(hwnd, 0x000B, enabled ? new IntPtr(1) : IntPtr.Zero, IntPtr.Zero); }
            catch { }
        }

        static IntPtr FindGameWindow(int pid)
        {
            IntPtr found = IntPtr.Zero;
            EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
            {
                uint wpid;
                GetWindowThreadProcessId(hwnd, out wpid);
                if ((int)wpid != pid || !IsWindowVisible(hwnd)) return true;
                StringBuilder sb = new StringBuilder(512);
                GetWindowTextW(hwnd, sb, sb.Capacity);
                if (sb.Length == 0) return true;
                found = hwnd;
                return false;
            }, IntPtr.Zero);
            return found;
        }

        static string StripGameTitleSuffixes(string title, string[] suffixes)
        {
            if (title == null) return "";
            if (suffixes == null) suffixes = new string[0];
            bool changed = true;
            int guard = 0;
            while (changed && guard++ < 64)
            {
                changed = false;
                foreach (string raw in suffixes)
                {
                    string s = (raw ?? "").Trim();
                    if (s.Length == 0) continue;
                    string withSpace = " " + s;
                    if (title.EndsWith(withSpace, StringComparison.Ordinal))
                    {
                        title = title.Substring(0, title.Length - withSpace.Length);
                        changed = true;
                        break;
                    }
                    if (title.EndsWith(s, StringComparison.Ordinal))
                    {
                        title = title.Substring(0, title.Length - s.Length);
                        changed = true;
                        break;
                    }
                }
            }
            return title.TrimEnd();
        }

        public static bool SetGameTitleSuffix(int pid, string suffix, string[] allSuffixes)
        {
            try
            {
                IntPtr hwnd = FindGameWindow(pid);
                if (hwnd == IntPtr.Zero) return false;
                StringBuilder sb = new StringBuilder(1024);
                GetWindowTextW(hwnd, sb, sb.Capacity);
                string title = sb.ToString();
                string baseTitle = StripGameTitleSuffixes(title, allSuffixes);
                string newTitle = baseTitle;
                string clean = (suffix ?? "").Trim();
                if (clean.Length > 0) newTitle = baseTitle + " " + clean;
                if (!string.Equals(newTitle, title, StringComparison.Ordinal)) SetWindowTextW(hwnd, newTitle);
                return true;
            }
            catch { return false; }
        }

        public static void ClearGameTitleSuffix(int pid, string[] allSuffixes)
        {
            try
            {
                IntPtr hwnd = FindGameWindow(pid);
                if (hwnd == IntPtr.Zero) return;
                StringBuilder sb = new StringBuilder(1024);
                GetWindowTextW(hwnd, sb, sb.Capacity);
                string title = sb.ToString();
                string baseTitle = StripGameTitleSuffixes(title, allSuffixes);
                if (!string.Equals(baseTitle, title, StringComparison.Ordinal)) SetWindowTextW(hwnd, baseTitle);
            }
            catch { }
        }

        public static string LastDiscovery = "";

        public static int FindGamePid()
        {
            StringBuilder log = new StringBuilder();
            try
            {
                Process[] named = Process.GetProcessesByName("Marchen Forest");
                log.Append("named=" + (named == null ? 0 : named.Length) + "; ");
                if (named != null && named.Length > 0) { LastDiscovery = log.ToString(); return named[0].Id; }
            }
            catch (Exception ex) { log.Append("named_ex=" + ex.Message + "; "); }
            try
            {
                IntPtr snap = CreateToolhelp32Snapshot(0x2, 0);
                if (snap != IntPtr.Zero && snap != new IntPtr(-1))
                {
                    try
                    {
                        PROCESSENTRY32W e = new PROCESSENTRY32W();
                        e.dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32W));
                        if (Process32FirstW(snap, ref e))
                        {
                            do
                            {
                                if (string.Equals(e.szExeFile, "Marchen Forest.exe", StringComparison.OrdinalIgnoreCase))
                                {
                                    LastDiscovery = log.ToString() + "toolhelp=hit;";
                                    return (int)e.th32ProcessID;
                                }
                            } while (Process32NextW(snap, ref e));
                        }
                    }
                    finally { CloseHandle(snap); }
                }
                log.Append("toolhelp=miss; ");
            }
            catch (Exception ex) { log.Append("toolhelp_ex=" + ex.Message + "; "); }
            try
            {
                IntPtr hwnd = FindWindowW(null, "Marchen Forest");
                if (hwnd == IntPtr.Zero) hwnd = FindWindowW("UnityWndClass", null);
                if (hwnd != IntPtr.Zero)
                {
                    uint pid;
                    GetWindowThreadProcessId(hwnd, out pid);
                    if (pid != 0)
                    {
                        LastDiscovery = log.ToString() + "window=hit;";
                        return (int)pid;
                    }
                }
                log.Append("window=miss; ");
            }
            catch (Exception ex) { log.Append("window_ex=" + ex.Message + "; "); }
            LastDiscovery = log.ToString();
            return 0;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr addr, UIntPtr size, uint type, uint protect);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr addr, UIntPtr size, uint type);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr addr, byte[] buffer, UIntPtr size, out UIntPtr written);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr CreateRemoteThread(IntPtr hProcess, IntPtr attrs, uint stackSize, IntPtr start, IntPtr param, uint flags, out uint tid);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern uint WaitForSingleObject(IntPtr handle, uint ms);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetExitCodeThread(IntPtr handle, out uint exitCode);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        static extern IntPtr GetModuleHandleA(string name);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        static extern IntPtr GetProcAddress(IntPtr module, string proc);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr LoadLibraryW(string path);

        public static string Inject(int pid, string dllPath)
        {
            if (pid <= 0) return L.Get("native.no_game_process");
            IntPtr hp = OpenProcess(0x1F0FFF, false, pid);
            if (hp == IntPtr.Zero) return L.F("native.open_process_failed", Marshal.GetLastWin32Error());
            IntPtr remote = IntPtr.Zero;
            IntPtr thread = IntPtr.Zero;
            try
            {
                byte[] data = Encoding.Unicode.GetBytes(dllPath + "\0");
                remote = VirtualAllocEx(hp, IntPtr.Zero, (UIntPtr)data.Length, 0x3000, 0x04);
                if (remote == IntPtr.Zero) return L.F("native.virtual_alloc_failed", Marshal.GetLastWin32Error());
                UIntPtr written;
                if (!WriteProcessMemory(hp, remote, data, (UIntPtr)data.Length, out written)) return L.F("native.write_memory_failed", Marshal.GetLastWin32Error());
                IntPtr k32 = GetModuleHandleA("kernel32.dll");
                IntPtr load = GetProcAddress(k32, "LoadLibraryW");
                if (load == IntPtr.Zero) return L.Get("native.load_library_missing");
                uint tid;
                thread = CreateRemoteThread(hp, IntPtr.Zero, 0, load, remote, 0, out tid);
                if (thread == IntPtr.Zero) return L.F("native.create_thread_failed", Marshal.GetLastWin32Error());
                uint wait = WaitForSingleObject(thread, 8000);
                if (wait != 0) return L.Get("native.thread_timeout");
                uint exit;
                if (!GetExitCodeThread(thread, out exit)) return L.Get("native.get_exit_code_failed");
                if (exit == 0) return L.F("native.load_library_failed", Marshal.GetLastWin32Error());
                return null;
            }
            finally
            {
                if (thread != IntPtr.Zero) CloseHandle(thread);
                if (remote != IntPtr.Zero) VirtualFreeEx(hp, remote, UIntPtr.Zero, 0x8000);
                CloseHandle(hp);
            }
        }
    }
}
