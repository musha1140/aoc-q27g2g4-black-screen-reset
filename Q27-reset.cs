using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

public static class Q27Tool
{
    // ---------- Windows display layout: "Disconnect this display" / "Extend" ----------
    [StructLayout(LayoutKind.Sequential)]
    public struct LUID
    {
        public uint LowPart;
        public int HighPart;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PATH_SOURCE
    {
        public LUID adapterId;
        public uint id;
        public uint modeInfoIdx;
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RATIONAL
    {
        public uint Numerator;
        public uint Denominator;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PATH_TARGET
    {
        public LUID adapterId;
        public uint id;
        public uint modeInfoIdx;
        public uint outputTechnology;
        public uint rotation;
        public uint scaling;
        public RATIONAL refreshRate;
        public uint scanLineOrdering;
        public int targetAvailable;
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PATH_INFO
    {
        public PATH_SOURCE sourceInfo;
        public PATH_TARGET targetInfo;
        public uint flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MODE_INFO
    {
        public uint infoType;
        public uint id;
        public LUID adapterId;
        public ulong u0;
        public ulong u1;
        public ulong u2;
        public ulong u3;
        public ulong u4;
        public ulong u5;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct TARGET_DEVICE_NAME
    {
        public uint type;
        public uint size;
        public LUID adapterId;
        public uint id;
        public uint flags;
        public uint outputTechnology;
        public ushort edidManufactureId;
        public ushort edidProductCodeId;
        public uint connectorInstance;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string monitorFriendlyDeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string monitorDevicePath;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct GET_ADVANCED_COLOR_INFO_2
    {
        public uint type;
        public uint size;
        public LUID adapterId;
        public uint id;
        public uint value;
        public uint colorEncoding;
        public uint bitsPerColorChannel;
        public uint activeColorMode;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SET_COLOR_STATE
    {
        public uint type;
        public uint size;
        public LUID adapterId;
        public uint id;
        public uint value;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmDeviceName;
        public ushort dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public uint dmFields;
        public int dmPositionX, dmPositionY;
        public uint dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public uint dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }

    [DllImport("user32.dll")]
    static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPaths, out uint numModes);

    [DllImport("user32.dll")]
    static extern int QueryDisplayConfig(uint flags, ref uint numPaths, [In, Out] PATH_INFO[] paths, ref uint numModes, [In, Out] MODE_INFO[] modes, IntPtr topologyId);

    [DllImport("user32.dll")]
    static extern int SetDisplayConfig(uint numPaths, [In] PATH_INFO[] paths, uint numModes, [In] MODE_INFO[] modes, uint flags);

    [DllImport("user32.dll", EntryPoint = "SetDisplayConfig")]
    static extern int SetDisplayConfigNoList(uint numPaths, IntPtr paths, uint numModes, IntPtr modes, uint flags);

    [DllImport("user32.dll")]
    static extern int DisplayConfigGetDeviceInfo(ref TARGET_DEVICE_NAME req);

    [DllImport("user32.dll")]
    static extern int DisplayConfigGetDeviceInfo(ref GET_ADVANCED_COLOR_INFO_2 req);

    [DllImport("user32.dll")]
    static extern int DisplayConfigSetDeviceInfo(ref SET_COLOR_STATE req);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplaySettingsEx(string dev, int modeNum, ref DEVMODE dm, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int ChangeDisplaySettingsEx(string dev, ref DEVMODE dm, IntPtr hwnd, uint flags, IntPtr lparam);

    const uint QDC_ONLY_ACTIVE_PATHS = 2;
    const uint SDC_TOPOLOGY_EXTEND = 0x4, SDC_USE_SUPPLIED = 0x20, SDC_APPLY = 0x80, SDC_SAVE = 0x200, SDC_ALLOW_CHANGES = 0x400;

    public static string SizeCheck()
    {
        int p = Marshal.SizeOf(typeof(PATH_INFO));
        int m = Marshal.SizeOf(typeof(MODE_INFO));
        int n = Marshal.SizeOf(typeof(TARGET_DEVICE_NAME));
        return (p == 72 && m == 64 && n == 420) ? "ok" : ("BAD sizes path=" + p + " mode=" + m + " name=" + n);
    }

    public static void Query(out PATH_INFO[] paths, out MODE_INFO[] modes)
    {
        uint np, nm;
        int r = GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out np, out nm);
        if (r != 0) throw new Exception("GetDisplayConfigBufferSizes failed, error " + r);
        paths = new PATH_INFO[np];
        modes = new MODE_INFO[nm];
        r = QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref np, paths, ref nm, modes, IntPtr.Zero);
        if (r != 0) throw new Exception("QueryDisplayConfig failed, error " + r);
        Array.Resize(ref paths, (int)np);
        Array.Resize(ref modes, (int)nm);
    }

    public static string TargetName(PATH_INFO p)
    {
        TARGET_DEVICE_NAME n = new TARGET_DEVICE_NAME();
        n.type = 2;
        n.size = (uint)Marshal.SizeOf(typeof(TARGET_DEVICE_NAME));
        n.adapterId = p.targetInfo.adapterId;
        n.id = p.targetInfo.id;
        int r = DisplayConfigGetDeviceInfo(ref n);
        if (r != 0) return "(name unavailable, error " + r + ")";
        return n.monitorFriendlyDeviceName + " | " + n.monitorDevicePath;
    }

    public static string Describe(PATH_INFO p, MODE_INFO[] modes)
    {
        string s = TargetName(p);
        double hz = p.targetInfo.refreshRate.Denominator == 0 ? 0 : (double)p.targetInfo.refreshRate.Numerator / p.targetInfo.refreshRate.Denominator;
        string src = "";
        uint si = p.sourceInfo.modeInfoIdx;
        if (si < modes.Length && modes[si].infoType == 1)
        {
            MODE_INFO m = modes[si];
            uint w = (uint)(m.u0 & 0xFFFFFFFF), h = (uint)(m.u0 >> 32);
            int x = (int)(uint)(m.u1 >> 32), y = (int)(uint)(m.u2 & 0xFFFFFFFF);
            src = w + "x" + h + " at (" + x + "," + y + ")";
        }
        return s + " | " + src + " | " + hz.ToString("0.00") + " Hz";
    }

    public static int Find(PATH_INFO[] paths, string match)
    {
        for (int i = 0; i < paths.Length; i++)
        {
            if (TargetName(paths[i]).IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0) return i;
        }
        return -1;
    }

    public static uint Technology(PATH_INFO[] paths, int idx)
    {
        return paths[idx].targetInfo.outputTechnology;
    }

    public static int GetColorInfo(PATH_INFO p, out uint val, out uint activeMode, out uint bpc)
    {
        GET_ADVANCED_COLOR_INFO_2 c = new GET_ADVANCED_COLOR_INFO_2();
        c.type = 15;
        c.size = (uint)Marshal.SizeOf(typeof(GET_ADVANCED_COLOR_INFO_2));
        c.adapterId = p.targetInfo.adapterId;
        c.id = p.targetInfo.id;
        int r = DisplayConfigGetDeviceInfo(ref c);
        val = c.value;
        activeMode = c.activeColorMode;
        bpc = c.bitsPerColorChannel;
        return r;
    }

    public static int DisableAcm(PATH_INFO p)
    {
        SET_COLOR_STATE s = new SET_COLOR_STATE();
        s.type = 17;
        s.size = (uint)Marshal.SizeOf(typeof(SET_COLOR_STATE));
        s.adapterId = p.targetInfo.adapterId;
        s.id = p.targetInfo.id;
        s.value = 0;
        return DisplayConfigSetDeviceInfo(ref s);
    }

    public static string FindGdiDevice(string match)
    {
        string found = "";
        int count = 0;
        MonitorEnumProc cb = delegate(IntPtr hMon, IntPtr hdc, ref RECT rc, IntPtr data)
        {
            MONITORINFOEX mi = new MONITORINFOEX();
            mi.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
            if (GetMonitorInfo(hMon, ref mi))
            {
                DISPLAY_DEVICE dd = new DISPLAY_DEVICE();
                dd.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
                if (EnumDisplayDevices(mi.szDevice, 0, ref dd, 1) && dd.DeviceID.IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    found = mi.szDevice;
                    count++;
                }
            }
            return true;
        };
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, cb, IntPtr.Zero);
        GC.KeepAlive(cb);
        return count == 1 ? found : "";
    }

    public static uint GetRefreshHz(string dev)
    {
        if (string.IsNullOrEmpty(dev)) return 0;
        DEVMODE dm = new DEVMODE();
        dm.dmSize = (ushort)Marshal.SizeOf(typeof(DEVMODE));
        return EnumDisplaySettingsEx(dev, -1, ref dm, 0) ? dm.dmDisplayFrequency : 0;
    }

    public static int SetRefreshHz(string dev, uint hz)
    {
        if (string.IsNullOrEmpty(dev)) return -1;
        DEVMODE dm = new DEVMODE();
        dm.dmSize = (ushort)Marshal.SizeOf(typeof(DEVMODE));
        if (!EnumDisplaySettingsEx(dev, -1, ref dm, 0)) return -2;
        dm.dmDisplayFrequency = hz;
        dm.dmFields = 0x00400000 | 0x00080000 | 0x00100000 | 0x00000020; // FREQUENCY | PELSWIDTH | PELSHEIGHT | POSITION
        return ChangeDisplaySettingsEx(dev, ref dm, IntPtr.Zero, 1, IntPtr.Zero); // CDS_UPDATEREGISTRY
    }

    // stop driving one monitor. Not stored as Windows' remembered layout.
    public static int Off(PATH_INFO[] paths, MODE_INFO[] modes, int idx)
    {
        PATH_INFO[] p2 = (PATH_INFO[])paths.Clone();
        p2[idx].flags &= ~1u;
        int r = SetDisplayConfig((uint)p2.Length, p2, (uint)modes.Length, modes, SDC_USE_SUPPLIED | SDC_APPLY | SDC_ALLOW_CHANGES);
        if (r == 0) return 0;
        PATH_INFO[] p3 = new PATH_INFO[paths.Length - 1];
        for (int i = 0, j = 0; i < paths.Length; i++)
        {
            if (i != idx) p3[j++] = paths[i];
        }
        return SetDisplayConfig((uint)p3.Length, p3, (uint)modes.Length, modes, SDC_USE_SUPPLIED | SDC_APPLY | SDC_ALLOW_CHANGES);
    }

    // put back an exact layout taken earlier
    public static int Restore(PATH_INFO[] paths, MODE_INFO[] modes)
    {
        return SetDisplayConfig((uint)paths.Length, paths, (uint)modes.Length, modes, SDC_USE_SUPPLIED | SDC_APPLY | SDC_ALLOW_CHANGES | SDC_SAVE);
    }

    // same as Win+P > Extend: Windows' remembered extended layout for the monitors now connected
    public static int Extend()
    {
        return SetDisplayConfigNoList(0, IntPtr.Zero, 0, IntPtr.Zero, SDC_TOPOLOGY_EXTEND | SDC_APPLY);
    }

    public static byte[] PathsToBytes(PATH_INFO[] a) { return ToBytes(a, Marshal.SizeOf(typeof(PATH_INFO))); }
    public static byte[] ModesToBytes(MODE_INFO[] a) { return ToBytes(a, Marshal.SizeOf(typeof(MODE_INFO))); }

    static byte[] ToBytes(Array a, int sz)
    {
        byte[] b = new byte[sz * a.Length];
        GCHandle h = GCHandle.Alloc(a, GCHandleType.Pinned);
        try { Marshal.Copy(h.AddrOfPinnedObject(), b, 0, b.Length); }
        finally { h.Free(); }
        return b;
    }

    // ---------- monitor control channel (DDC/CI): talks to ONE monitor only ----------
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int left, top, right, bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MONITORINFOEX
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceString;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct PHYSICAL_MONITOR
    {
        public IntPtr hPhysicalMonitor;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szPhysicalMonitorDescription;
    }

    delegate bool MonitorEnumProc(IntPtr hMon, IntPtr hdc, ref RECT rc, IntPtr data);

    [DllImport("user32.dll")]
    static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc cb, IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetMonitorInfo(IntPtr hMon, ref MONITORINFOEX mi);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplayDevices(string device, uint idx, ref DISPLAY_DEVICE dd, uint flags);

    [DllImport("dxva2.dll", SetLastError = true)]
    static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMon, out uint n);

    [DllImport("dxva2.dll", SetLastError = true)]
    static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMon, uint n, [In, Out] PHYSICAL_MONITOR[] arr);

    [DllImport("dxva2.dll", SetLastError = true)]
    static extern bool DestroyPhysicalMonitors(uint n, [In] PHYSICAL_MONITOR[] arr);

    [DllImport("dxva2.dll", SetLastError = true)]
    static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr h, byte code, out uint type, out uint cur, out uint max);

    [DllImport("dxva2.dll", SetLastError = true)]
    static extern bool SetVCPFeature(IntPtr h, byte code, uint val);

    // the desktop monitor whose device path contains match; IntPtr.Zero unless exactly one matches
    public static IntPtr FindMonitor(string match)
    {
        IntPtr found = IntPtr.Zero;
        int count = 0;
        MonitorEnumProc cb = delegate(IntPtr hMon, IntPtr hdc, ref RECT rc, IntPtr data)
        {
            MONITORINFOEX mi = new MONITORINFOEX();
            mi.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
            if (GetMonitorInfo(hMon, ref mi))
            {
                DISPLAY_DEVICE dd = new DISPLAY_DEVICE();
                dd.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
                if (EnumDisplayDevices(mi.szDevice, 0, ref dd, 1) && dd.DeviceID.IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    found = hMon;
                    count++;
                }
            }
            return true;
        };
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, cb, IntPtr.Zero);
        GC.KeepAlive(cb);
        return count == 1 ? found : IntPtr.Zero;
    }

    static bool Open(IntPtr hMon, out PHYSICAL_MONITOR[] pm, out uint n)
    {
        pm = null;
        if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out n) || n == 0) return false;
        pm = new PHYSICAL_MONITOR[n];
        return GetPhysicalMonitorsFromHMONITOR(hMon, n, pm);
    }

    // current value of one monitor setting, or -1 when the monitor does not answer
    public static long VcpRead(IntPtr hMon, byte code)
    {
        uint cur, max;
        return VcpReadFull(hMon, code, out cur, out max) ? (long)(cur & 0xFFFF) : -1;
    }

    public static bool VcpReadFull(IntPtr hMon, byte code, out uint cur, out uint max)
    {
        cur = 0;
        max = 0;
        PHYSICAL_MONITOR[] pm;
        uint n;
        if (!Open(hMon, out pm, out n)) return false;
        try
        {
            uint t;
            return GetVCPFeatureAndVCPFeatureReply(pm[0].hPhysicalMonitor, code, out t, out cur, out max);
        }
        finally
        {
            DestroyPhysicalMonitors(n, pm);
        }
    }

    public static bool VcpWrite(IntPtr hMon, byte code, uint val)
    {
        PHYSICAL_MONITOR[] pm;
        uint n;
        if (!Open(hMon, out pm, out n)) return false;
        try
        {
            return SetVCPFeature(pm[0].hPhysicalMonitor, code, val);
        }
        finally
        {
            DestroyPhysicalMonitors(n, pm);
        }
    }
}

class Program
{
    static string _action = "Fix";
    static string _match = "AOC2702";
    static int _sleepSeconds = 20;
    static int _gapSeconds = 30;
    static int _settleSeconds = 30;
    static bool _keepHz = false;
    static bool _noAsk = false;
    static bool _showHelp = false;

    static string _logPath;
    static string _stateFile;

    static readonly Dictionary<int, string> InputNames = new Dictionary<int, string>
    {
        { 1, "VGA" },
        { 3, "DVI" },
        { 15, "DisplayPort" },
        { 16, "DisplayPort 2" },
        { 17, "HDMI 1" },
        { 18, "HDMI 2" }
    };

    static readonly Dictionary<int, string> PowerNames = new Dictionary<int, string>
    {
        { 1, "on" },
        { 2, "standby" },
        { 3, "suspend" },
        { 4, "sleep" },
        { 5, "off" }
    };

    struct LayoutState
    {
        public Q27Tool.PATH_INFO[] paths;
        public Q27Tool.MODE_INFO[] modes;
    }

    struct ColorStateInfo
    {
        public bool ok;
        public string label;
        public uint val;
        public uint mode;
        public uint bpc;
    }

    static int Main(string[] args)
    {
        bool pauseOnExit = (args.Length == 0);
        int exitCode = 0;

        try
        {
            try { Console.Title = "Q27 reset"; } catch { }

            string here = AppDomain.CurrentDomain.BaseDirectory;
            _logPath = Path.Combine(here, "Q27-reset.log");
            _stateFile = Path.Combine(here, "q27-layout.bin");

            if (!ParseArgs(args))
            {
                return 2;
            }

            if (_showHelp)
            {
                PrintHelp();
                return 0;
            }

            exitCode = Run();
        }
        catch (Exception ex)
        {
            Say("ERROR: " + ex.Message);
            exitCode = 1;
        }
        finally
        {
            if (pauseOnExit && !Console.IsInputRedirected)
            {
                Console.WriteLine();
                Console.Write("Press any key to exit...");
                try { Console.ReadKey(true); } catch { }
            }
        }

        return exitCode;
    }

    static bool ParseArgs(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];
            string key = arg;
            string inlineVal = null;

            int eq = arg.IndexOf('=');
            int col = arg.IndexOf(':');
            int sep = (eq > 0 && (col < 0 || eq < col)) ? eq : col;
            if (sep > 0)
            {
                key = arg.Substring(0, sep);
                inlineVal = arg.Substring(sep + 1);
            }

            string norm = key.TrimStart('-', '/').ToLowerInvariant();

            if (norm == "help" || norm == "h" || norm == "?")
            {
                _showHelp = true;
                return true;
            }
            else if (norm == "action")
            {
                string val = inlineVal != null ? inlineVal : (i + 1 < args.Length ? args[++i] : null);
                if (string.IsNullOrEmpty(val))
                {
                    Console.Error.WriteLine("Missing value for -Action. Expected: Fix, Show, or Button.");
                    return false;
                }
                if (val.Equals("Fix", StringComparison.OrdinalIgnoreCase)) _action = "Fix";
                else if (val.Equals("Show", StringComparison.OrdinalIgnoreCase)) _action = "Show";
                else if (val.Equals("Button", StringComparison.OrdinalIgnoreCase)) _action = "Button";
                else
                {
                    Console.Error.WriteLine("Invalid -Action '{0}'. Expected: Fix, Show, or Button.", val);
                    return false;
                }
            }
            else if (norm == "match")
            {
                string val = inlineVal != null ? inlineVal : (i + 1 < args.Length ? args[++i] : null);
                if (string.IsNullOrEmpty(val))
                {
                    Console.Error.WriteLine("Missing value for -Match.");
                    return false;
                }
                _match = val;
            }
            else if (norm == "sleepseconds")
            {
                string val = inlineVal != null ? inlineVal : (i + 1 < args.Length ? args[++i] : null);
                int parsed;
                if (string.IsNullOrEmpty(val) || !int.TryParse(val, out parsed) || parsed < 0)
                {
                    Console.Error.WriteLine("Invalid -SleepSeconds value.");
                    return false;
                }
                _sleepSeconds = parsed;
            }
            else if (norm == "gapseconds")
            {
                string val = inlineVal != null ? inlineVal : (i + 1 < args.Length ? args[++i] : null);
                int parsed;
                if (string.IsNullOrEmpty(val) || !int.TryParse(val, out parsed) || parsed < 0)
                {
                    Console.Error.WriteLine("Invalid -GapSeconds value.");
                    return false;
                }
                _gapSeconds = parsed;
            }
            else if (norm == "settleseconds")
            {
                string val = inlineVal != null ? inlineVal : (i + 1 < args.Length ? args[++i] : null);
                int parsed;
                if (string.IsNullOrEmpty(val) || !int.TryParse(val, out parsed) || parsed < 0)
                {
                    Console.Error.WriteLine("Invalid -SettleSeconds value.");
                    return false;
                }
                _settleSeconds = parsed;
            }
            else if (norm == "keephz")
            {
                _keepHz = true;
            }
            else if (norm == "noask")
            {
                _noAsk = true;
            }
            else
            {
                Console.Error.WriteLine("Unknown argument: {0}", arg);
                PrintHelp();
                return false;
            }
        }
        return true;
    }

    static void PrintHelp()
    {
        Console.WriteLine("Q27-reset.exe - AOC Q27G2G4 DisplayPort black-screen reset tool");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  Q27-reset.exe [options]");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  -Action <Fix|Show|Button>  Reset mode (default: Fix)");
        Console.WriteLine("  -Match <text>              Monitor device ID substring (default: AOC2702)");
        Console.WriteLine("  -SleepSeconds <n>          Seconds monitor sleeps while signal stays on (default: 20)");
        Console.WriteLine("  -GapSeconds <n>            Seconds PC stops sending signal (default: 30)");
        Console.WriteLine("  -SettleSeconds <n>         Seconds PC sends signal again before wake (default: 30)");
        Console.WriteLine("  -KeepHz                    Do not drop >60 Hz displays to 60 Hz before reset");
        Console.WriteLine("  -NoAsk                     Do not prompt for confirmation (unattended mode)");
        Console.WriteLine("  -Help                      Show this help message and exit");
    }

    static int Run()
    {
        string chk = Q27Tool.SizeCheck();
        if (chk != "ok")
        {
            Say("STOP: internal check failed (" + chk + "). Nothing was changed.");
            return 2;
        }

        Say(string.Format("==== Q27 reset  {0}  action={1}  monitor={2} ====", DateTime.Now.ToString("yyyy-MM-dd"), _action, _match));
        LayoutState l = GetLayout();
        int idx = Q27Tool.Find(l.paths, _match);
        string pc = PcStateLine(l, idx);
        ReportChanges(pc);
        Say(pc);
        ShowLayout(l, "displays Windows is driving now:");

        if (_action == "Show")
        {
            if (idx < 0)
            {
                Say("no driven display matches '" + _match + "'");
            }
            else
            {
                Say(string.Format("the monitor says: input = {0}, power = {1}, {2}", InputText(DdcRead(0x60)), PowerText(DdcRead(0xD6)), DdcFreqText()));
            }
            Say("look only: nothing was changed");
            return 0;
        }

        if (idx < 0)
        {
            if (!IsMonitorPresent(_match))
            {
                Say("Windows does not see any monitor matching '" + _match + "' (is it switched on?). Nothing was changed.");
                return 1;
            }
            Say("The monitor is connected but is not part of the desktop. Asking Windows to extend the desktop to it (same as Win+P > Extend).");
            Say(string.Format("EXTEND result code {0} (0 = done)", Q27Tool.Extend()));
            Thread.Sleep(5000);
            l = GetLayout();
            ShowLayout(l, "displays Windows is driving now:");
            idx = Q27Tool.Find(l.paths, _match);
            if (idx < 0)
            {
                Say("The monitor is still not part of the desktop. Stopping here; nothing else was changed.");
                return 1;
            }
        }

        int origHz = PrepareForReset();
        l = GetLayout();
        idx = Q27Tool.Find(l.paths, _match);

        if (_action == "Button")
        {
            ButtonRound();
            bool? backBtn = AskBack();
            if (backBtn.HasValue)
            {
                Say("RESULT (answer typed by the person at the PC): method = button, picture back = " + (backBtn.Value ? "YES" : "NO"));
            }
            OfferRestoreHz(origHz, backBtn);
            return 0;
        }

        // Fix
        int inputVal = DdcRead(0x60);
        if (inputVal < 0)
        {
            Say("The monitor does not answer on its control channel (DDC/CI).");
            Say("   Either DDC/CI is switched off in the monitor menu (Extra > DDC/CI), or the monitor is listening to a");
            Say("   different input (monitor menu: Extra > Input Select). Falling back to the reset that needs the power button.");
            ButtonRound();
            bool? backFallback = AskBack();
            if (backFallback.HasValue)
            {
                Say("RESULT (answer typed by the person at the PC): method = button, picture back = " + (backFallback.Value ? "YES" : "NO"));
            }
            OfferRestoreHz(origHz, backFallback);
            return 0;
        }

        Say(string.Format("the monitor says: input = {0}, power = {1}, {2}", InputText(inputVal), PowerText(DdcRead(0xD6)), DdcFreqText()));

        // Input check: 10 = DisplayPort
        if (idx >= 0 && Q27Tool.Technology(l.paths, idx) == 10 && (inputVal & 0xFF) != 0x0F)
        {
            Say(string.Format("The PC drives this monitor over DisplayPort, but the monitor is listening to {0}. Switching it to DisplayPort.", InputText(inputVal)));
            bool sentInput = DdcWrite(0x60, 0x0F);
            Thread.Sleep(5000);
            Say(string.Format("   command {0}; the monitor now says input = {1}", sentInput ? "sent" : "NOT accepted", InputText(DdcRead(0x60))));
        }

        HandsFreeRound();
        Say("Hands-free reset finished.");
        bool? back = AskBack();
        if (!back.HasValue)
        {
            Say("Not asked (unattended run). Look at the monitor: no script can see whether the picture is on.");
            OfferRestoreHz(origHz, null);
            return 0;
        }

        Say("RESULT (answer typed by the person at the PC): method = hands-free, picture back = " + (back.Value ? "YES" : "NO"));
        if (back.Value)
        {
            OfferRestoreHz(origHz, true);
        }
        else
        {
            Console.Write("  Try the older reset now? It needs you to press the monitor power button. Type Y or N, then Enter: ");
            string ans = Console.ReadLine();
            if (ans != null && Regex.IsMatch(ans, @"^\s*[yY]"))
            {
                ButtonRound();
                bool? back2 = AskBack();
                if (back2.HasValue)
                {
                    Say("RESULT (answer typed by the person at the PC): method = button, picture back = " + (back2.Value ? "YES" : "NO"));
                }
                if (back2 == true)
                {
                    OfferRestoreHz(origHz, true);
                }
                else
                {
                    Console.WriteLine("  Still black: use the plug-pull method in README.md, section 5c.");
                }
            }
        }

        return 0;
    }

    static void Say(string m)
    {
        string line = string.Format("{0}  {1}", DateTime.Now.ToString("HH:mm:ss"), m);
        Console.WriteLine(line);
        try
        {
            File.AppendAllText(_logPath, line + Environment.NewLine, Encoding.UTF8);
        }
        catch { }
    }

    static void Countdown(int sec, string what)
    {
        for (int s = sec; s > 0; s -= 5)
        {
            Say(string.Format("   {0}: {1} s left", what, s));
            Thread.Sleep(Math.Min(5, s) * 1000);
        }
    }

    static LayoutState GetLayout()
    {
        Q27Tool.PATH_INFO[] p;
        Q27Tool.MODE_INFO[] m;
        Q27Tool.Query(out p, out m);
        LayoutState ls = new LayoutState();
        ls.paths = p;
        ls.modes = m;
        return ls;
    }

    static void ShowLayout(LayoutState l, string title)
    {
        Say(title);
        for (int i = 0; i < l.paths.Length; i++)
        {
            Say(string.Format("   [{0}] {1}", i, Q27Tool.Describe(l.paths[i], l.modes)));
        }
    }

    static void SaveLayout(LayoutState l)
    {
        byte[] pb = Q27Tool.PathsToBytes(l.paths);
        byte[] mb = Q27Tool.ModesToBytes(l.modes);
        byte[] lenBytes = BitConverter.GetBytes(pb.Length);
        byte[] all = new byte[lenBytes.Length + pb.Length + mb.Length];
        Buffer.BlockCopy(lenBytes, 0, all, 0, lenBytes.Length);
        Buffer.BlockCopy(pb, 0, all, lenBytes.Length, pb.Length);
        Buffer.BlockCopy(mb, 0, all, lenBytes.Length + pb.Length, mb.Length);
        File.WriteAllBytes(_stateFile, all);
    }

    static int DdcRead(byte code)
    {
        for (int i = 0; i < 3; i++)
        {
            IntPtr h = Q27Tool.FindMonitor(_match);
            if (h != IntPtr.Zero)
            {
                long v = Q27Tool.VcpRead(h, code);
                if (v >= 0) return (int)v;
            }
            Thread.Sleep(400);
        }
        return -1;
    }

    static bool DdcWrite(byte code, uint value)
    {
        for (int i = 0; i < 3; i++)
        {
            IntPtr h = Q27Tool.FindMonitor(_match);
            if (h != IntPtr.Zero && Q27Tool.VcpWrite(h, code, value)) return true;
            Thread.Sleep(400);
        }
        return false;
    }

    static bool DdcReadFull(byte code, out uint cur, out uint max)
    {
        cur = 0;
        max = 0;
        for (int i = 0; i < 3; i++)
        {
            IntPtr h = Q27Tool.FindMonitor(_match);
            if (h != IntPtr.Zero)
            {
                if (Q27Tool.VcpReadFull(h, code, out cur, out max)) return true;
            }
            Thread.Sleep(400);
        }
        return false;
    }

    static ColorStateInfo GetColorInfo(LayoutState l, int idx)
    {
        ColorStateInfo ci = new ColorStateInfo();
        if (idx < 0)
        {
            ci.ok = false;
            ci.label = "none";
            return ci;
        }
        uint val, mode, bpc;
        int r = Q27Tool.GetColorInfo(l.paths[idx], out val, out mode, out bpc);
        if (r != 0)
        {
            ci.ok = false;
            ci.label = "unsupported";
            return ci;
        }
        string modeName;
        switch (mode)
        {
            case 0: modeName = "SDR"; break;
            case 1: modeName = "ACM"; break;
            case 2: modeName = "HDR"; break;
            default: modeName = "mode-" + mode; break;
        }
        ci.ok = true;
        ci.val = val;
        ci.mode = mode;
        ci.bpc = bpc;
        ci.label = string.Format("{0} ({1}bpc, flags=0x{2:X})", modeName, bpc, val);
        return ci;
    }

    static string DdcFreqText()
    {
        uint vcur, vmax, hcur, hmax;
        bool vok = DdcReadFull(0xAE, out vcur, out vmax);
        bool hok = DdcReadFull(0xAC, out hcur, out hmax);
        string vs = vok ? string.Format("{0:0.00} Hz", vcur / 100.0) : "no answer";
        string hs = hok ? string.Format("{0} Hz", (hmax * 65536) + hcur) : "no answer";
        return string.Format("vfreq = {0}, hfreq = {1}", vs, hs);
    }

    static string InputText(int v)
    {
        if (v < 0) return "no answer";
        int k = v & 0xFF;
        string n;
        if (!InputNames.TryGetValue(k, out n)) n = "unknown";
        return string.Format("{0} (0x{1:X2})", n, k);
    }

    static string PowerText(int v)
    {
        if (v < 0) return "no answer";
        int k = v & 0xFF;
        string n;
        if (!PowerNames.TryGetValue(k, out n)) n = "unknown";
        return string.Format("{0} (0x{1:X2})", n, k);
    }

    static bool IsMonitorPresent(string match)
    {
        try
        {
            using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT DeviceID, Status FROM Win32_PnPEntity WHERE PNPClass='Monitor'"))
            {
                foreach (ManagementObject obj in searcher.Get())
                {
                    object devIdObj = obj["DeviceID"];
                    object statusObj = obj["Status"];
                    string devId = devIdObj != null ? devIdObj.ToString() : "";
                    string status = statusObj != null ? statusObj.ToString() : "";
                    if (devId.IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0 && status.Equals("OK", StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
        }
        catch { }
        return false;
    }

    static string PcStateLine(LayoutState l, int idx)
    {
        List<string> parts = new List<string>();

        // windows
        try
        {
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
            {
                object cb = key != null ? key.GetValue("CurrentBuild") : null;
                object ubr = key != null ? key.GetValue("UBR") : null;
                parts.Add(string.Format("windows={0}.{1}", cb, ubr));
            }
        }
        catch { parts.Add("windows=?"); }

        // graphics
        try
        {
            List<string> g = new List<string>();
            using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Name, DriverVersion, PNPDeviceID FROM Win32_VideoController"))
            {
                foreach (ManagementObject obj in searcher.Get())
                {
                    string pnp = obj["PNPDeviceID"] != null ? obj["PNPDeviceID"].ToString() : "";
                    if (pnp.StartsWith("PCI\\", StringComparison.OrdinalIgnoreCase))
                    {
                        string name = obj["Name"] != null ? obj["Name"].ToString() : "";
                        string drv = obj["DriverVersion"] != null ? obj["DriverVersion"].ToString() : "";
                        g.Add(name + " " + drv);
                    }
                }
            }
            parts.Add("graphics=" + string.Join(" + ", g.ToArray()));
        }
        catch { parts.Add("graphics=?"); }

        // power-plan
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo("powercfg.exe", "/getactivescheme");
            psi.RedirectStandardOutput = true;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            using (Process proc = Process.Start(psi))
            {
                string output = proc.StandardOutput.ReadToEnd();
                proc.WaitForExit(3000);
                Match m = Regex.Match(output, @"\((.+)\)");
                parts.Add("power-plan=" + (m.Success ? m.Groups[1].Value : "?"));
            }
        }
        catch { parts.Add("power-plan=?"); }

        // last-update
        try
        {
            string latestId = null;
            DateTime latestDate = DateTime.MinValue;
            using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT HotFixID, InstalledOn FROM Win32_QuickFixEngineering"))
            {
                foreach (ManagementObject obj in searcher.Get())
                {
                    string id = obj["HotFixID"] != null ? obj["HotFixID"].ToString() : null;
                    string inst = obj["InstalledOn"] != null ? obj["InstalledOn"].ToString() : null;
                    DateTime dt;
                    if (!string.IsNullOrEmpty(inst) && DateTime.TryParse(inst, out dt))
                    {
                        if (dt >= latestDate)
                        {
                            latestDate = dt;
                            latestId = id;
                        }
                    }
                }
            }
            if (!string.IsNullOrEmpty(latestId))
                parts.Add(string.Format("last-update={0} {1}", latestId, latestDate.ToString("yyyy-MM-dd")));
            else
                parts.Add("last-update=?");
        }
        catch { parts.Add("last-update=?"); }

        // boot
        try
        {
            using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT LastBootUpTime FROM Win32_OperatingSystem"))
            {
                string bootStr = null;
                foreach (ManagementObject obj in searcher.Get())
                {
                    string raw = obj["LastBootUpTime"] != null ? obj["LastBootUpTime"].ToString() : null;
                    if (!string.IsNullOrEmpty(raw))
                    {
                        DateTime dt = ManagementDateTimeConverter.ToDateTime(raw);
                        bootStr = dt.ToString("yyyy-MM-dd HH:mm");
                        break;
                    }
                }
                parts.Add("boot=" + (bootStr ?? "?"));
            }
        }
        catch { parts.Add("boot=?"); }

        // adv-color
        try
        {
            ColorStateInfo ci = GetColorInfo(l, idx);
            parts.Add("adv-color=" + ci.label);
        }
        catch { parts.Add("adv-color=?"); }

        // target-hz
        try
        {
            string dev = Q27Tool.FindGdiDevice(_match);
            uint hz = Q27Tool.GetRefreshHz(dev);
            parts.Add("target-hz=" + (hz > 0 ? (hz + "Hz") : "?"));
        }
        catch { parts.Add("target-hz=?"); }

        return "pc-state | " + string.Join(" | ", parts.ToArray());
    }

    static void ReportChanges(string now)
    {
        if (!File.Exists(_logPath)) return;
        string prev = null;
        try
        {
            foreach (string line in File.ReadAllLines(_logPath, Encoding.UTF8))
            {
                if (line.IndexOf("pc-state | ", StringComparison.Ordinal) >= 0) prev = line;
            }
        }
        catch { return; }

        if (string.IsNullOrEmpty(prev)) return;
        prev = prev.Substring(prev.IndexOf("pc-state | ", StringComparison.Ordinal));

        Dictionary<string, string> oldMap = new Dictionary<string, string>();
        string[] prevParts = prev.Split(new string[] { " | " }, StringSplitOptions.None);
        for (int p = 1; p < prevParts.Length; p++)
        {
            int eq = prevParts[p].IndexOf('=');
            if (eq > 0) oldMap[prevParts[p].Substring(0, eq)] = prevParts[p].Substring(eq + 1);
        }

        bool any = false;
        string[] nowParts = now.Split(new string[] { " | " }, StringSplitOptions.None);
        for (int p = 1; p < nowParts.Length; p++)
        {
            int eq = nowParts[p].IndexOf('=');
            if (eq <= 0) continue;
            string k = nowParts[p].Substring(0, eq);
            string v = nowParts[p].Substring(eq + 1);
            string oldVal;
            if (oldMap.TryGetValue(k, out oldVal) && oldVal != v)
            {
                Say(string.Format("   CHANGED since the last run: {0}: {1}  ->  {2}", k, oldVal, v));
                any = true;
            }
        }
        if (!any) Say("   PC state: nothing changed since the last run");
    }

    static bool? AskBack()
    {
        if (_noAsk) return null;
        while (true)
        {
            Console.Write("  Is the picture back on the monitor? Type Y or N, then Enter: ");
            string a = Console.ReadLine();
            if (a == null) return null;
            if (Regex.IsMatch(a, @"^\s*[yY]")) return true;
            if (Regex.IsMatch(a, @"^\s*[nN]")) return false;
        }
    }

    static void HandsFreeRound()
    {
        LayoutState saved = GetLayout();
        SaveLayout(saved);

        Say("step 1 of 4: telling the monitor to sleep");
        bool sent = DdcWrite(0xD6, 4);
        Thread.Sleep(3000);
        Say(string.Format("   command {0}; the monitor reports power = {1}", sent ? "sent" : "NOT accepted", PowerText(DdcRead(0xD6))));
        Countdown(Math.Max(0, _sleepSeconds - 3), "monitor asleep, picture still being sent");

        Say("step 2 of 4: the PC stops sending the picture");
        LayoutState now = GetLayout();
        int i = Q27Tool.Find(now.paths, _match);
        if (i < 0)
            Say("   the monitor already left the desktop by itself; nothing to switch off");
        else
            Say(string.Format("   OFF result code {0} (0 = done)", Q27Tool.Off(now.paths, now.modes, i)));
        Countdown(_gapSeconds, "no picture being sent");

        Say("step 3 of 4: the PC sends the picture again");
        int r = Q27Tool.Restore(saved.paths, saved.modes);
        Say(string.Format("   ON (saved layout put back) result code {0} (0 = done)", r));
        if (r != 0)
        {
            Say(string.Format("   EXTEND result code {0} (0 = done)", Q27Tool.Extend()));
        }
        Countdown(_settleSeconds, "picture being sent, monitor still asleep");

        Say("step 4 of 4: telling the monitor to wake");
        sent = DdcWrite(0xD6, 1);
        Thread.Sleep(8000);
        Say(string.Format("   command {0}; the monitor reports power = {1}", sent ? "sent" : "NOT accepted", PowerText(DdcRead(0xD6))));

        LayoutState end = GetLayout();
        if (Q27Tool.Find(end.paths, _match) < 0)
        {
            Say("   the monitor is missing from the desktop; putting the saved layout back once more");
            Say(string.Format("   ON result code {0} (0 = done)", Q27Tool.Restore(saved.paths, saved.modes)));
            Thread.Sleep(3000);
            end = GetLayout();
        }
        ShowLayout(end, "displays Windows is driving at the end:");
    }

    static int PrepareForReset()
    {
        int origHz = 0;
        LayoutState l = GetLayout();
        int i = Q27Tool.Find(l.paths, _match);
        if (i < 0) return origHz;

        ColorStateInfo ci = GetColorInfo(l, i);
        if (ci.ok && (ci.mode == 1 || (ci.val & 0x80) != 0))
        {
            Say(string.Format("step 0: Windows Auto Color Management is ON ({0}); disabling it on this monitor", ci.label));
            int r = Q27Tool.DisableAcm(l.paths[i]);
            Thread.Sleep(1000);
            LayoutState l2 = GetLayout();
            ColorStateInfo ci2 = GetColorInfo(l2, Q27Tool.Find(l2.paths, _match));
            Say(string.Format("   ACM off result code {0} (0 = done); adv-color is now {1}", r, ci2.label));
        }

        if (!_keepHz)
        {
            string dev = Q27Tool.FindGdiDevice(_match);
            uint hz = Q27Tool.GetRefreshHz(dev);
            if (hz > 65)
            {
                origHz = (int)hz;
                Say(string.Format("step 0: monitor is at {0} Hz; dropping to 60 Hz for the reset (pass -KeepHz to skip)", origHz));
                int r = Q27Tool.SetRefreshHz(dev, 60);
                Thread.Sleep(3000);
                Say(string.Format("   60 Hz switch result code {0} (0 = done); monitor now at {1} Hz", r, Q27Tool.GetRefreshHz(dev)));
            }
        }
        return origHz;
    }

    static void OfferRestoreHz(int origHz, bool? pictureBack)
    {
        if (origHz <= 65) return;
        if (_noAsk)
        {
            Say(string.Format("   leaving monitor at 60 Hz (unattended run; was {0} Hz before reset)", origHz));
            return;
        }
        if (pictureBack != true) return;
        Console.Write("  Switch refresh rate back to {0} Hz now (keeping ACM off)? Type Y or N, then Enter: ", origHz);
        string a = Console.ReadLine();
        if (a != null && Regex.IsMatch(a, @"^\s*[yY]"))
        {
            string dev = Q27Tool.FindGdiDevice(_match);
            int r = Q27Tool.SetRefreshHz(dev, (uint)origHz);
            Thread.Sleep(2000);
            Say(string.Format("   restore {0} Hz result code {1} (0 = done); monitor now at {2} Hz", origHz, r, Q27Tool.GetRefreshHz(dev)));
        }
        else
        {
            Say("   keeping monitor at 60 Hz");
        }
    }

    static void ButtonRound()
    {
        LayoutState saved = GetLayout();
        SaveLayout(saved);
        int i = Q27Tool.Find(saved.paths, _match);
        if (i < 0)
        {
            Say("no driven display matches '" + _match + "'; nothing done");
            return;
        }

        Console.WriteLine();
        Console.WriteLine("  ----------------------------------------------------------");
        Console.WriteLine("   The PC will stop sending the picture for {0} seconds.", _gapSeconds);
        Console.WriteLine("   GET READY TO DO THIS AS SOON AS THE COUNTDOWN STARTS:");
        Console.WriteLine("     1. Press the monitor power button OFF");
        Console.WriteLine("     2. Count to three");
        Console.WriteLine("     3. Press the monitor power button ON");
        Console.WriteLine("     4. Hands off");
        Console.WriteLine("  ----------------------------------------------------------");
        Console.WriteLine();

        for (int p = 4; p > 0; p--)
        {
            Say(string.Format("   get ready: stopping picture in {0} s...", p));
            Thread.Sleep(1000);
        }
        Say(string.Format("OFF result code {0} (0 = done)", Q27Tool.Off(saved.paths, saved.modes, i)));
        Countdown(_gapSeconds, "no picture being sent (button off, count to three, on)");
        Say(string.Format("ON (saved layout put back) result code {0} (0 = done)", Q27Tool.Restore(saved.paths, saved.modes)));
        Thread.Sleep(3000);
        ShowLayout(GetLayout(), "displays Windows is driving at the end:");
    }
}
