using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace SSBypasser
{
    /// <summary>
    /// Handles detection and display-affinity management for the Windows taskbar.
    /// Supports primary and secondary (multi-monitor) taskbars on Windows 10/11.
    /// </summary>
    public static class TaskbarHandler
    {
        #region P/Invoke declarations

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern IntPtr FindWindowEx(IntPtr hWndParent, IntPtr hWndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("shell32.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern IntPtr SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out int lpdwProcessId);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        [StructLayout(LayoutKind.Sequential)]
        private struct APPBARDATA
        {
            public uint cbSize;
            public IntPtr hWnd;
            public uint uCallbackMessage;
            public uint uEdge;
            public RECT rc;
            public int lParam;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        // SHAppBarMessage message constants
        private const uint ABM_GETSTATE = 0x00000004;
        private const uint ABM_GETTASKBARPOS = 0x00000005;

        // SHAppBarMessage state flags
        private const int ABS_AUTOHIDE = 0x0000001;

        // Taskbar edge constants
        private const uint ABE_LEFT = 0;
        private const uint ABE_TOP = 1;
        private const uint ABE_RIGHT = 2;
        private const uint ABE_BOTTOM = 3;

        #endregion

        /// <summary>
        /// Describes the position of the taskbar on screen.
        /// </summary>
        public enum TaskbarPosition
        {
            Bottom,
            Top,
            Left,
            Right,
            Unknown
        }

        /// <summary>
        /// Finds all taskbar window handles (primary + secondary monitors).
        /// </summary>
        /// <returns>List of valid taskbar HWNDs.</returns>
        public static List<IntPtr> FindAllTaskbars()
        {
            var taskbars = new List<IntPtr>();

            // Primary taskbar (Shell_TrayWnd)
            var primaryTaskbar = FindWindow("Shell_TrayWnd", null);
            if (primaryTaskbar != IntPtr.Zero && IsWindow(primaryTaskbar))
            {
                taskbars.Add(primaryTaskbar);
            }

            // Secondary taskbars on additional monitors (Shell_SecondaryTrayWnd)
            var secondaryTaskbar = IntPtr.Zero;
            while (true)
            {
                secondaryTaskbar = FindWindowEx(IntPtr.Zero, secondaryTaskbar, "Shell_SecondaryTrayWnd", null);
                if (secondaryTaskbar == IntPtr.Zero) break;
                if (IsWindow(secondaryTaskbar))
                {
                    taskbars.Add(secondaryTaskbar);
                }
            }

            return taskbars;
        }

        /// <summary>
        /// Checks whether the taskbar is set to auto-hide.
        /// When auto-hide is enabled, we skip hiding since the taskbar
        /// is already mostly invisible.
        /// </summary>
        /// <returns>True if auto-hide is enabled.</returns>
        public static bool IsTaskbarAutoHide()
        {
            var abd = new APPBARDATA();
            abd.cbSize = (uint)Marshal.SizeOf(typeof(APPBARDATA));

            var result = SHAppBarMessage(ABM_GETSTATE, ref abd);
            return (result.ToInt64() & ABS_AUTOHIDE) == ABS_AUTOHIDE;
        }

        /// <summary>
        /// Gets the current position of the primary taskbar.
        /// </summary>
        /// <returns>The taskbar position (Bottom, Top, Left, Right).</returns>
        public static TaskbarPosition GetTaskbarPosition()
        {
            var abd = new APPBARDATA();
            abd.cbSize = (uint)Marshal.SizeOf(typeof(APPBARDATA));
            abd.hWnd = FindWindow("Shell_TrayWnd", null);

            if (abd.hWnd == IntPtr.Zero) return TaskbarPosition.Unknown;

            SHAppBarMessage(ABM_GETTASKBARPOS, ref abd);

            switch (abd.uEdge)
            {
                case ABE_BOTTOM: return TaskbarPosition.Bottom;
                case ABE_TOP:    return TaskbarPosition.Top;
                case ABE_LEFT:   return TaskbarPosition.Left;
                case ABE_RIGHT:  return TaskbarPosition.Right;
                default:         return TaskbarPosition.Unknown;
            }
        }

        /// <summary>
        /// Process names for shell overlay windows that should be hidden
        /// along with the taskbar (Start Menu, Search, etc.).
        /// </summary>
        private static readonly string[] ShellOverlayProcessNames = new string[]
        {
            "startmenuexperiencehost",  // Start Menu (Win 10/11)
            "searchhost",               // Search UI (Win 11)
            "searchapp",                // Search UI (Win 10)
            "searchui",                 // Search UI (older Win 10)
            "shellexperiencehost",      // Action Center, Notification Center
            "cortana",                  // Cortana
        };

        /// <summary>
        /// Finds all shell overlay windows (Start Menu, Search, Action Center, etc.)
        /// that are currently visible. These are separate processes from explorer.exe
        /// on Windows 10/11.
        /// </summary>
        /// <returns>List of visible shell overlay window handles.</returns>
        public static List<IntPtr> FindShellOverlayWindows()
        {
            var overlays = new List<IntPtr>();

            EnumWindows(delegate (IntPtr hWnd, IntPtr lParam)
            {
                if (!IsWindowVisible(hWnd)) return true;

                // Get process ID for this window
                GetWindowThreadProcessId(hWnd, out int processId);
                if (processId == 0) return true;

                // Get process name
                var processName = GetProcessName(processId);
                if (string.IsNullOrEmpty(processName)) return true;

                // Check if this is a shell overlay process
                var lowerName = processName.ToLowerInvariant();
                foreach (var target in ShellOverlayProcessNames)
                {
                    if (lowerName.Contains(target))
                    {
                        overlays.Add(hWnd);
                        break;
                    }
                }

                return true;
            }, IntPtr.Zero);

            return overlays;
        }

        /// <summary>
        /// Gets the process executable name (without path/extension) from a process ID.
        /// </summary>
        private static string GetProcessName(int processId)
        {
            var hProcess = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
            if (hProcess == IntPtr.Zero) return null;

            try
            {
                var buffer = new StringBuilder(1024);
                uint size = 1024;
                if (QueryFullProcessImageName(hProcess, 0, buffer, ref size))
                {
                    var fullPath = buffer.ToString();
                    // Extract just the filename without extension
                    var lastSlash = fullPath.LastIndexOf('\\');
                    var fileName = lastSlash >= 0 ? fullPath.Substring(lastSlash + 1) : fullPath;
                    var dotIndex = fileName.LastIndexOf('.');
                    return dotIndex >= 0 ? fileName.Substring(0, dotIndex) : fileName;
                }
            }
            finally
            {
                CloseHandle(hProcess);
            }

            return null;
        }

        /// <summary>
        /// Sets or clears WDA_EXCLUDEFROMCAPTURE on all taskbar windows
        /// AND all shell overlay windows (Start Menu, Search, etc.).
        /// When hidden=true, these will be invisible to screen capture
        /// but remain fully visible and usable locally.
        /// </summary>
        /// <param name="hidden">True to hide from capture, false to restore.</param>
        public static void SetTaskbarCaptureHidden(bool hidden)
        {
            var affinity = hidden ? 0x11 : 0x0; // WDA_EXCLUDEFROMCAPTURE : WDA_NONE

            // Hide taskbar windows
            var taskbars = FindAllTaskbars();
            foreach (var hWnd in taskbars)
            {
                try { WindowHandler.SetWindowDisplayAffinity(hWnd, affinity); }
                catch { }
            }

            // Hide shell overlay windows (Start Menu, Search, etc.)
            var overlays = FindShellOverlayWindows();
            foreach (var hWnd in overlays)
            {
                try { WindowHandler.SetWindowDisplayAffinity(hWnd, affinity); }
                catch { }
            }
        }

        /// <summary>
        /// Continuously enforces hide-from-capture on shell overlay windows.
        /// Call this from the timer tick when taskbar hiding is enabled,
        /// because Start Menu and Search windows are created/destroyed
        /// dynamically and need affinity re-applied each time they appear.
        /// </summary>
        public static void EnforceShellOverlayHiding()
        {
            var overlays = FindShellOverlayWindows();
            foreach (var hWnd in overlays)
            {
                try
                {
                    // Only apply if not already hidden
                    if (WindowHandler.GetWindowDisplayAffinity(hWnd) == 0)
                    {
                        WindowHandler.SetWindowDisplayAffinity(hWnd, 0x11);
                    }
                }
                catch { }
            }
        }

        /// <summary>
        /// Checks whether the primary taskbar is currently hidden from capture.
        /// </summary>
        /// <returns>True if the taskbar has WDA_EXCLUDEFROMCAPTURE set.</returns>
        public static bool IsTaskbarCaptureHidden()
        {
            var primaryTaskbar = FindWindow("Shell_TrayWnd", null);
            if (primaryTaskbar == IntPtr.Zero) return false;

            return WindowHandler.GetWindowDisplayAffinity(primaryTaskbar) > 0;
        }
    }
}
