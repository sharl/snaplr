using System;
using System.Runtime.InteropServices;

class Program {
    [StructLayout(LayoutKind.Sequential)]
    struct RECT {
        public int left;
        public int top;
        public int right;
        public int bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MONITORINFO {
        public uint cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool IsZoomed(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    private static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

    private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;

    // 左端に「張り付いている」とみなす誤差(px)。DWM の見えないリサイズ境界ぶんを含む
    private const int EDGE_TOLERANCE = 8;

    static void Main(string[] args) {
        // 座標を実ピクセルで扱う（取れなければそのまま続行）
        try { SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2); } catch { }

        IntPtr hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return;

        // 最大化・最小化中の窓は対象外
        if (IsZoomed(hwnd) || IsIconic(hwnd)) return;

        RECT rect;
        if (!GetWindowRect(hwnd, out rect)) return;

        IntPtr hMonitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
        MONITORINFO mi = new MONITORINFO();
        mi.cbSize = (uint)Marshal.SizeOf(typeof(MONITORINFO));
        if (!GetMonitorInfo(hMonitor, ref mi)) return;

        RECT work = mi.rcWork;
        int width = rect.right - rect.left;

        bool toRight;
        if (args.Length > 0 && string.Equals(args[0], "right", StringComparison.OrdinalIgnoreCase)) {
            toRight = true;
        } else if (args.Length > 0 && string.Equals(args[0], "left", StringComparison.OrdinalIgnoreCase)) {
            toRight = false;
        } else {
            // トグル: 左端に張り付いていれば右端へ、そうでなければ左端へ
            toRight = Math.Abs(rect.left - work.left) <= EDGE_TOLERANCE;
        }

        int x = toRight ? work.right - width : work.left;
        SetWindowPos(hwnd, IntPtr.Zero, x, rect.top, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
    }
}
