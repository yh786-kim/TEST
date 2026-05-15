// LangHelper v9 - TSF(Text Services Framework) 기반 한/영 감지
//   파란  큰 원 = 한글
//   빨간  큰 원 = 영문 대문자(Caps Lock ON)
//   빨간 작은 원 = 영문 소문자
// 종료: Ctrl+Alt+Q

using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// TSF COM 인터페이스 — Windows 작업표시줄 한/영 아이콘이 쓰는 방법
[ComImport, Guid("AA80E801-2021-11D2-93E0-0060B067B86E")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ITfThreadMgr {
    void Activate(out int ptid);
    void Deactivate();
    void CreateDocumentMgr(out IntPtr ppDm);
    void EnumDocumentMgrs(out IntPtr ppEnum);
    void GetFocus(out IntPtr ppDm);
    void SetFocus(IntPtr pDm);
    void AssociateFocus(IntPtr hwnd, IntPtr pDm, out IntPtr ppPrevDm);
    void IsThreadFocus(IntPtr pDm, [MarshalAs(UnmanagedType.Bool)] out bool pfIsThreadFocus);
    void GetFunctionProvider(ref Guid clsid, out IntPtr ppFuncProv);
    void EnumFunctionProviders(out IntPtr ppEnum);
    void GetGlobalCompartment(out ITfCompartmentMgr ppCompMgr);
}

[ComImport, Guid("7DCF57AC-18AD-438B-824D-979BffB74B7C")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ITfCompartmentMgr {
    void GetCompartment(ref Guid rguid, out ITfCompartment ppcomp);
    void ClearCompartment(int tid, ref Guid rguid);
    void EnumCompartments(out IntPtr ppEnum);
}

[ComImport, Guid("BB08F7A9-607A-4384-8623-056892B64371")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ITfCompartment {
    void SetValue(int tid, [In, MarshalAs(UnmanagedType.Struct)] ref object pvarValue);
    void GetValue([Out, MarshalAs(UnmanagedType.Struct)] out object pvarValue);
    void AdviseSink(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] object punk, out int pdwCookie);
    void UnadviseSink(int dwCookie);
}

class LangHelper : Form
{
    delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
    delegate void   WinEventProc(IntPtr hHook, uint ev, IntPtr hwnd,
                                  int idObj, int idChild, uint tid, uint ms);

    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc cb, IntPtr hMod, uint tid);
    [DllImport("user32.dll")] static extern bool   UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hhk, int n, IntPtr wp, IntPtr lp);
    [DllImport("user32.dll")] static extern bool   PostMessage(IntPtr hwnd, uint msg, IntPtr wp, IntPtr lp);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern short  GetKeyState(int vk);
    [DllImport("user32.dll")] static extern bool   GetCursorPos(out POINT pt);
    [DllImport("user32.dll")] static extern bool   RegisterHotKey(IntPtr hwnd, int id, int mod, int vk);
    [DllImport("user32.dll")] static extern bool   UnregisterHotKey(IntPtr hwnd, int id);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")] static extern int    ReleaseDC(IntPtr hwnd, IntPtr hdc);
    [DllImport("user32.dll")] static extern bool   UpdateLayeredWindow(
        IntPtr hwnd, IntPtr hdcDst, ref POINT ptDst, ref SIZE sz,
        IntPtr hdcSrc, ref POINT ptSrc, uint crKey, ref BLENDFUNCTION bf, uint flags);
    [DllImport("user32.dll")] static extern bool   SetProcessDPIAware();
    [DllImport("user32.dll")] static extern uint   GetWindowThreadProcessId(IntPtr hwnd, IntPtr lpPid);
    [DllImport("user32.dll")] static extern bool   AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(
        uint evMin, uint evMax, IntPtr hMod, WinEventProc proc,
        uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] static extern bool   UnhookWinEvent(IntPtr hHook);
    [DllImport("gdi32.dll")]  static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll")]  static extern bool   DeleteDC(IntPtr hdc);
    [DllImport("gdi32.dll")]  static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);
    [DllImport("gdi32.dll")]  static extern bool   DeleteObject(IntPtr h);
    [DllImport("gdi32.dll")]  static extern IntPtr CreateDIBSection(
        IntPtr hdc, ref BITMAPINFO bmi, uint usage, out IntPtr bits, IntPtr sec, uint offset);
    [DllImport("gdi32.dll")]  static extern int    GetDeviceCaps(IntPtr hdc, int cap);
    [DllImport("gdi32.dll")]  static extern bool   GdiFlush();
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
    [DllImport("kernel32.dll")] static extern uint  GetCurrentThreadId();

    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)]
    struct SIZE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
    [StructLayout(LayoutKind.Sequential)]
    struct BITMAPINFOHEADER {
        public uint biSize; public int biWidth, biHeight;
        public ushort biPlanes, biBitCount;
        public uint biCompression, biSizeImage;
        public int biXPelsPerMeter, biYPelsPerMeter;
        public uint biClrUsed, biClrImportant;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct BITMAPINFO { public BITMAPINFOHEADER bmiHeader; public uint bmiColors; }
    [StructLayout(LayoutKind.Sequential)]
    struct KBDLLHOOKSTRUCT {
        public uint vkCode, scanCode, flags, time;
        public IntPtr dwExtraInfo;
    }

    const int  WH_KEYBOARD_LL          = 13;
    const int  WH_MOUSE_LL             = 14;
    const int  HC_ACTION               = 0;
    const int  WM_LBUTTONDOWN          = 0x0201;
    const int  WM_RBUTTONDOWN          = 0x0204;
    const int  WM_MBUTTONDOWN          = 0x0207;
    const int  WM_KEYDOWN              = 0x0100;
    const int  WM_KEYUP                = 0x0101;
    const int  WM_SYSKEYDOWN           = 0x0104;
    const int  WM_SYSKEYUP             = 0x0105;
    const uint WM_APP_REFRESH          = 0x8001;
    const uint WM_APP_MODE             = 0x8002;
    const int  WS_EX_LAYERED           = 0x00080000;
    const int  WS_EX_TRANSPARENT       = 0x00000020;
    const int  WS_EX_TOOLWINDOW        = 0x00000080;
    const int  WS_EX_NOACTIVATE        = 0x08000000;
    const uint ULW_ALPHA               = 2;
    const byte AC_SRC_ALPHA            = 1;
    const int  MOD_CONTROL             = 0x0002;
    const int  MOD_ALT                 = 0x0001;
    const int  MOD_NOREPEAT            = 0x4000;
    const int  WM_HOTKEY               = 0x0312;
    const int  LOGPIXELSX              = 88;
    const int  VK_CAPITAL              = 0x14;
    const int  VK_HANGUL               = 0x15;
    const int  VK_RMENU                = 0xA5;
    const int  HOTKEY_ID               = 1;
    const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
    const uint WINEVENT_OUTOFCONTEXT   = 0x0000;
    const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
    const int  LARGE_DIA               = 14;
    const int  SMALL_DIA               = 9;
    const int  POLL_MS                 = 100;

    // TSF CLSID / GUID
    static readonly Guid _clsidTfThreadMgr = new Guid("529a9e6b-6587-4f23-ab9e-9c7d683e3c50");
    static readonly Guid _guidKbdOpenClose  = new Guid("58273aad-01bb-4164-95c6-755ba0b5162d");

    HookProc     _keyProc, _mouseProc;
    WinEventProc _fgProc;
    IntPtr       _keyHook, _mouseHook, _fgHook;
    int          _mode         = 0;
    POINT        _lastPt       = new POINT { X = -9999, Y = -9999 };
    int          _lastDrawMode = -1;
    System.Windows.Forms.Timer _posTmr;
    IntPtr       _hwnd;
    Thread        _readerThread;
    AutoResetEvent _readerSignal;
    volatile bool  _readerRunning;
    ITfCompartment _tsfComp;   // 글로벌 TSF 컴파트먼트 (STA reader 스레드 전용)

    LangHelper() {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar   = false;
        TopMost         = true;
        Width = Height  = 32;
        Left  = Top     = -500;
        _posTmr = new System.Windows.Forms.Timer { Interval = 16 };
        _posTmr.Tick += (s, e) => MoveIndicator();
    }

    protected override CreateParams CreateParams {
        get {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT |
                          WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override void OnPaintBackground(System.Windows.Forms.PaintEventArgs e) { }
    protected override void OnPaint(System.Windows.Forms.PaintEventArgs e) { }

    protected override void OnLoad(EventArgs e) {
        base.OnLoad(e);
        _hwnd = Handle;
        RegisterHotKey(_hwnd, HOTKEY_ID, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, (int)'Q');
        IntPtr hMod = GetModuleHandle(null);
        _keyProc   = KeyHook;
        _mouseProc = MouseHook;
        _fgProc    = ForegroundChanged;
        _keyHook   = SetWindowsHookEx(WH_KEYBOARD_LL, _keyProc,   hMod, 0);
        _mouseHook = SetWindowsHookEx(WH_MOUSE_LL,    _mouseProc, hMod, 0);
        _fgHook    = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND,
                                     IntPtr.Zero, _fgProc, 0, 0,
                                     WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
        _readerSignal  = new AutoResetEvent(false);
        _readerRunning = true;
        // TSF는 STA 스레드에서만 동작
        _readerThread  = new Thread(ReaderLoop) { IsBackground = true, Name = "IMEReader" };
        _readerThread.SetApartmentState(ApartmentState.STA);
        _readerThread.Start();
        _readerSignal.Set();
        _posTmr.Start();
    }

    protected override void OnFormClosed(FormClosedEventArgs e) {
        _readerRunning = false;
        _readerSignal.Set();
        _posTmr.Stop();
        if (_keyHook   != IntPtr.Zero) UnhookWindowsHookEx(_keyHook);
        if (_mouseHook != IntPtr.Zero) UnhookWindowsHookEx(_mouseHook);
        if (_fgHook    != IntPtr.Zero) UnhookWinEvent(_fgHook);
        UnregisterHotKey(_hwnd, HOTKEY_ID);
        base.OnFormClosed(e);
    }

    protected override void WndProc(ref Message m) {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID) {
            Application.Exit(); return;
        }
        if (m.Msg == (int)WM_APP_REFRESH) {
            _readerSignal.Set(); return;
        }
        if (m.Msg == (int)WM_APP_MODE) {
            _mode = m.WParam.ToInt32();
            DrawIndicator(); return;
        }
        base.WndProc(ref m);
    }

    // 훅 콜백: PostMessage만, 즉시 반환 — AttachThreadInput 절대 금지
    IntPtr KeyHook(int nCode, IntPtr wParam, IntPtr lParam) {
        if (nCode == HC_ACTION) {
            int msg = wParam.ToInt32();
            if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN ||
                msg == WM_KEYUP   || msg == WM_SYSKEYUP) {
                PostMessage(_hwnd, WM_APP_REFRESH, IntPtr.Zero, IntPtr.Zero);
            }
        }
        return CallNextHookEx(_keyHook, nCode, wParam, lParam);
    }

    IntPtr MouseHook(int nCode, IntPtr wParam, IntPtr lParam) {
        if (nCode == HC_ACTION) {
            int msg = wParam.ToInt32();
            if (msg == WM_LBUTTONDOWN || msg == WM_RBUTTONDOWN || msg == WM_MBUTTONDOWN)
                _readerSignal.Set();
        }
        return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    void ForegroundChanged(IntPtr hHook, uint ev, IntPtr hwnd,
                            int idObj, int idChild, uint tid, uint ms) {
        if (hwnd == _hwnd) return;
        _readerSignal.Set();
    }

    void ReaderLoop() {
        // TSF 글로벌 컴파트먼트 초기화 (STA 스레드)
        ITfThreadMgr     tsfMgr    = null;
        ITfCompartmentMgr tsfGlobal = null;
        try {
            tsfMgr = (ITfThreadMgr)Activator.CreateInstance(
                         Type.GetTypeFromCLSID(_clsidTfThreadMgr));
            int clientId;
            tsfMgr.Activate(out clientId);
            tsfMgr.GetGlobalCompartment(out tsfGlobal);
            if (tsfGlobal != null) {
                Guid g = _guidKbdOpenClose;
                tsfGlobal.GetCompartment(ref g, out _tsfComp);
            }
        } catch { }

        while (_readerRunning) {
            _readerSignal.WaitOne(POLL_MS);
            if (!_readerRunning) break;

            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == _hwnd) continue;

            int mode = ReadMode(fg);
            PostMessage(_hwnd, WM_APP_MODE, new IntPtr(mode), IntPtr.Zero);
        }

        // TSF 정리
        if (_tsfComp   != null) { Marshal.ReleaseComObject(_tsfComp);   _tsfComp   = null; }
        if (tsfGlobal  != null) { Marshal.ReleaseComObject(tsfGlobal);                     }
        if (tsfMgr     != null) {
            try { tsfMgr.Deactivate(); } catch { }
            Marshal.ReleaseComObject(tsfMgr);
        }
    }

    // 1차: TSF 글로벌 컴파트먼트 GUID_COMPARTMENT_KEYBOARD_OPENCLOSE
    //      → 한국어 IME가 모드 변경 시 업데이트, Chrome 포함 모든 앱 공통
    // 2차: AttachThreadInput + VK_HANGUL (TSF 미응답 앱 폴백)
    int ReadMode(IntPtr fg) {
        bool caps = (GetKeyState(VK_CAPITAL) & 1) != 0;

        if (_tsfComp != null) {
            try {
                object val;
                _tsfComp.GetValue(out val);
                if (val is int)  return ((int)val  != 0) ? 2 : (caps ? 1 : 0);
                if (val is bool) return ((bool)val)      ? 2 : (caps ? 1 : 0);
            } catch { }
        }

        // 폴백: AttachThreadInput + VK_HANGUL
        uint fgTid  = GetWindowThreadProcessId(fg, IntPtr.Zero);
        uint ourTid = GetCurrentThreadId();
        bool attached = (fgTid != 0 && fgTid != ourTid)
                        && AttachThreadInput(ourTid, fgTid, true);
        int  hangul = GetKeyState(VK_HANGUL)  & 1;
        caps = (GetKeyState(VK_CAPITAL) & 1) != 0;
        if (attached) AttachThreadInput(ourTid, fgTid, false);
        return (hangul != 0) ? 2 : (caps ? 1 : 0);
    }

    void MoveIndicator() {
        POINT pt;
        if (!GetCursorPos(out pt)) return;
        if (pt.X == _lastPt.X && pt.Y == _lastPt.Y && _mode == _lastDrawMode) return;
        DrawAt(pt);
    }

    void DrawIndicator() {
        POINT pt;
        if (!GetCursorPos(out pt)) return;
        DrawAt(pt);
    }

    void DrawAt(POINT pt) {
        _lastPt = pt; _lastDrawMode = _mode;
        IntPtr hdcSrc = GetDC(IntPtr.Zero);
        float  dpi    = GetDeviceCaps(hdcSrc, LOGPIXELSX);
        if (dpi < 1f) dpi = 96f;
        int  dia = (int)((_mode == 0 ? SMALL_DIA : LARGE_DIA) * dpi / 96f + 0.5f);
        int  off = Math.Max(2, (int)(3.5f / 25.4f * dpi + 0.5f));
        byte R, G, B;
        if (_mode == 2) { R = 0; G = 100; B = 220; } else { R = 220; G = 50; B = 50; }
        int    sz     = dia + 4;
        IntPtr hdcMem = CreateCompatibleDC(hdcSrc);
        var    bmi    = new BITMAPINFO {
            bmiHeader = new BITMAPINFOHEADER {
                biSize = (uint)Marshal.SizeOf(typeof(BITMAPINFOHEADER)),
                biWidth = sz, biHeight = -sz, biPlanes = 1, biBitCount = 32
            }
        };
        IntPtr bits;
        IntPtr hBmp = CreateDIBSection(hdcSrc, ref bmi, 0, out bits, IntPtr.Zero, 0);
        if (hBmp == IntPtr.Zero) { DeleteDC(hdcMem); ReleaseDC(IntPtr.Zero, hdcSrc); return; }
        IntPtr hOld = SelectObject(hdcMem, hBmp);
        float r = dia * 0.5f, r2 = r * r, ro = r + 1.5f, ro2 = ro * ro;
        int cx = sz / 2, cy = sz / 2;
        var pix = new int[sz * sz];
        for (int y = 0; y < sz; y++) {
            float dy = y - cy;
            for (int x = 0; x < sz; x++) {
                float dx = x - cx, d2 = dx * dx + dy * dy;
                byte a = 0;
                if      (d2 <= r2)  a = 210;
                else if (d2 <= ro2) a = (byte)(210f * (1f - (d2 - r2) / (ro2 - r2)) + 0.5f);
                if (a > 0) {
                    byte pB = (byte)(B * a / 255), pG = (byte)(G * a / 255), pR = (byte)(R * a / 255);
                    pix[y * sz + x] = (a << 24) | (pR << 16) | (pG << 8) | pB;
                }
            }
        }
        Marshal.Copy(pix, 0, bits, sz * sz);
        GdiFlush();
        POINT ptS = new POINT();
        POINT ptD = new POINT { X = pt.X + off, Y = pt.Y + off };
        SIZE  wSz = new SIZE  { cx = sz, cy = sz };
        var   bf  = new BLENDFUNCTION { BlendOp = 0, BlendFlags = 0,
                                        SourceConstantAlpha = 255, AlphaFormat = AC_SRC_ALPHA };
        UpdateLayeredWindow(_hwnd, hdcSrc, ref ptD, ref wSz, hdcMem, ref ptS, 0, ref bf, ULW_ALPHA);
        SelectObject(hdcMem, hOld); DeleteObject(hBmp); DeleteDC(hdcMem);
        ReleaseDC(IntPtr.Zero, hdcSrc);
    }

    static Mutex _mutex;

    [STAThread]
    static void Main() {
        bool createdNew;
        _mutex = new Mutex(true, "LangHelper_SingleInstance", out createdNew);
        if (!createdNew) { _mutex.Dispose(); return; }
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new LangHelper());
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
