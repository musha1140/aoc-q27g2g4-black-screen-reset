<# : batch part. Windows runs these few lines, PowerShell skips them.
@echo off
title Q27 reset
set "Q27_SELF=%~f0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "& ([scriptblock]::Create([IO.File]::ReadAllText($env:Q27_SELF))) %*"
echo.
pause
exit /b
#>
param(
    [ValidateSet('Fix', 'Show', 'Button')] [string]$Action = 'Fix',
    [string]$Match = 'AOC2702',   # a piece of the monitor's Windows device ID
    [int]$SleepSeconds = 20,      # monitor asleep while the PC still sends the picture
    [int]$GapSeconds = 30,        # the PC sends no picture
    [int]$SettleSeconds = 30,     # the PC sends the picture again, monitor still asleep
    [switch]$KeepHz,              # do not temporarily drop >60 Hz displays to 60 Hz before resetting
    [switch]$NoAsk                # do not ask "is the picture back?" (for unattended runs)
)
# Q27-reset.cmd : ONE FILE. Double-click it.
#
# Brings back an AOC Q27G2G4 that is black with a white power light on DisplayPort,
# WITHOUT touching the monitor and WITHOUT pulling its plug.
#
#   Fix    (default) hands-free reset:
#            0. if the monitor is connected but not part of the desktop, extend the desktop to it
#            0. disable Windows Auto Color Management (ACM) on this monitor if enabled
#            0. if driven above 60 Hz (e.g. 144 Hz), drop to 60 Hz for the reset (offers to restore after)
#            0. if the monitor is listening to the wrong input, switch it to the one Windows drives
#            1. tell the monitor to sleep            (monitor control channel, DDC/CI)
#            2. the PC stops sending the picture     (same as "Disconnect this display")
#            3. the PC sends the picture again       (same as "Extend desktop to this display")
#            4. tell the monitor to wake
#          If the monitor does not answer on its control channel, it falls back to Button.
#   Button the older reset: a signal gap during which YOU press the monitor's power button off and on.
#   Show   look only. Lists the displays, ACM/color state, DDC/CI input/power/frequencies, and PC state.
#
# Every run writes Q27-reset.log next to this file, including the Windows build, graphics driver,
# power plan, last update, boot time, ACM state and refresh rate, and says which CHANGED since last run.
# Needs no administrator rights and installs nothing. Windows PowerShell 5.1.
$ErrorActionPreference = 'Stop'

$Self = $env:Q27_SELF
if (-not $Self) { Write-Host 'Start this by double-clicking Q27-reset.cmd.'; exit 2 }
$Here = Split-Path -Parent $Self
$Log = Join-Path $Here 'Q27-reset.log'
$StateFile = Join-Path $Here 'q27-layout.bin'

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class Q27Tool {
    // ---------- Windows display layout: "Disconnect this display" / "Extend" ----------
    [StructLayout(LayoutKind.Sequential)] public struct LUID { public uint LowPart; public int HighPart; }
    [StructLayout(LayoutKind.Sequential)] public struct PATH_SOURCE { public LUID adapterId; public uint id; public uint modeInfoIdx; public uint statusFlags; }
    [StructLayout(LayoutKind.Sequential)] public struct RATIONAL { public uint Numerator; public uint Denominator; }
    [StructLayout(LayoutKind.Sequential)] public struct PATH_TARGET {
        public LUID adapterId; public uint id; public uint modeInfoIdx; public uint outputTechnology; public uint rotation; public uint scaling;
        public RATIONAL refreshRate; public uint scanLineOrdering; public int targetAvailable; public uint statusFlags;
    }
    [StructLayout(LayoutKind.Sequential)] public struct PATH_INFO { public PATH_SOURCE sourceInfo; public PATH_TARGET targetInfo; public uint flags; }
    [StructLayout(LayoutKind.Sequential)] public struct MODE_INFO {
        public uint infoType; public uint id; public LUID adapterId;
        public ulong u0; public ulong u1; public ulong u2; public ulong u3; public ulong u4; public ulong u5;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct TARGET_DEVICE_NAME {
        public uint type; public uint size; public LUID adapterId; public uint id;
        public uint flags; public uint outputTechnology; public ushort edidManufactureId; public ushort edidProductCodeId; public uint connectorInstance;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string monitorFriendlyDeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string monitorDevicePath;
    }
    [StructLayout(LayoutKind.Sequential)] public struct GET_ADVANCED_COLOR_INFO_2 {
        public uint type; public uint size; public LUID adapterId; public uint id;
        public uint value; public uint colorEncoding; public uint bitsPerColorChannel; public uint activeColorMode;
    }
    [StructLayout(LayoutKind.Sequential)] public struct SET_COLOR_STATE {
        public uint type; public uint size; public LUID adapterId; public uint id;
        public uint value;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct DEVMODE {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public ushort dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public uint dmFields;
        public int dmPositionX, dmPositionY;
        public uint dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public uint dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }

    [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPaths, out uint numModes);
    [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags, ref uint numPaths, [In, Out] PATH_INFO[] paths, ref uint numModes, [In, Out] MODE_INFO[] modes, IntPtr topologyId);
    [DllImport("user32.dll")] static extern int SetDisplayConfig(uint numPaths, [In] PATH_INFO[] paths, uint numModes, [In] MODE_INFO[] modes, uint flags);
    [DllImport("user32.dll", EntryPoint = "SetDisplayConfig")] static extern int SetDisplayConfigNoList(uint numPaths, IntPtr paths, uint numModes, IntPtr modes, uint flags);
    [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(ref TARGET_DEVICE_NAME req);
    [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(ref GET_ADVANCED_COLOR_INFO_2 req);
    [DllImport("user32.dll")] static extern int DisplayConfigSetDeviceInfo(ref SET_COLOR_STATE req);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettingsEx(string dev, int modeNum, ref DEVMODE dm, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ChangeDisplaySettingsEx(string dev, ref DEVMODE dm, IntPtr hwnd, uint flags, IntPtr lparam);

    const uint QDC_ONLY_ACTIVE_PATHS = 2;
    const uint SDC_TOPOLOGY_EXTEND = 0x4, SDC_USE_SUPPLIED = 0x20, SDC_APPLY = 0x80, SDC_SAVE = 0x200, SDC_ALLOW_CHANGES = 0x400;

    public static string SizeCheck() {
        int p = Marshal.SizeOf(typeof(PATH_INFO)), m = Marshal.SizeOf(typeof(MODE_INFO)), n = Marshal.SizeOf(typeof(TARGET_DEVICE_NAME));
        return (p == 72 && m == 64 && n == 420) ? "ok" : ("BAD sizes path=" + p + " mode=" + m + " name=" + n);
    }
    public static void Query(out PATH_INFO[] paths, out MODE_INFO[] modes) {
        uint np, nm;
        int r = GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out np, out nm);
        if (r != 0) throw new Exception("GetDisplayConfigBufferSizes failed, error " + r);
        paths = new PATH_INFO[np]; modes = new MODE_INFO[nm];
        r = QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref np, paths, ref nm, modes, IntPtr.Zero);
        if (r != 0) throw new Exception("QueryDisplayConfig failed, error " + r);
        Array.Resize(ref paths, (int)np); Array.Resize(ref modes, (int)nm);
    }
    public static string TargetName(PATH_INFO p) {
        TARGET_DEVICE_NAME n = new TARGET_DEVICE_NAME();
        n.type = 2; n.size = (uint)Marshal.SizeOf(typeof(TARGET_DEVICE_NAME)); n.adapterId = p.targetInfo.adapterId; n.id = p.targetInfo.id;
        int r = DisplayConfigGetDeviceInfo(ref n);
        if (r != 0) return "(name unavailable, error " + r + ")";
        return n.monitorFriendlyDeviceName + " | " + n.monitorDevicePath;
    }
    public static string Describe(PATH_INFO p, MODE_INFO[] modes) {
        string s = TargetName(p);
        double hz = p.targetInfo.refreshRate.Denominator == 0 ? 0 : (double)p.targetInfo.refreshRate.Numerator / p.targetInfo.refreshRate.Denominator;
        string src = "";
        uint si = p.sourceInfo.modeInfoIdx;
        if (si < modes.Length && modes[si].infoType == 1) {
            MODE_INFO m = modes[si];
            uint w = (uint)(m.u0 & 0xFFFFFFFF), h = (uint)(m.u0 >> 32);
            int x = (int)(uint)(m.u1 >> 32), y = (int)(uint)(m.u2 & 0xFFFFFFFF);
            src = w + "x" + h + " at (" + x + "," + y + ")";
        }
        return s + " | " + src + " | " + hz.ToString("0.00") + " Hz";
    }
    public static int Find(PATH_INFO[] paths, string match) {
        for (int i = 0; i < paths.Length; i++)
            if (TargetName(paths[i]).IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0) return i;
        return -1;
    }
    public static uint Technology(PATH_INFO[] paths, int idx) { return paths[idx].targetInfo.outputTechnology; }
    public static int GetColorInfo(PATH_INFO p, out uint val, out uint activeMode, out uint bpc) {
        GET_ADVANCED_COLOR_INFO_2 c = new GET_ADVANCED_COLOR_INFO_2();
        c.type = 15; c.size = (uint)Marshal.SizeOf(typeof(GET_ADVANCED_COLOR_INFO_2));
        c.adapterId = p.targetInfo.adapterId; c.id = p.targetInfo.id;
        int r = DisplayConfigGetDeviceInfo(ref c);
        val = c.value; activeMode = c.activeColorMode; bpc = c.bitsPerColorChannel;
        return r;
    }
    public static int DisableAcm(PATH_INFO p) {
        SET_COLOR_STATE s = new SET_COLOR_STATE();
        s.type = 17; s.size = (uint)Marshal.SizeOf(typeof(SET_COLOR_STATE));
        s.adapterId = p.targetInfo.adapterId; s.id = p.targetInfo.id; s.value = 0;
        return DisplayConfigSetDeviceInfo(ref s);
    }
    public static string FindGdiDevice(string match) {
        string found = ""; int count = 0;
        MonitorEnumProc cb = delegate(IntPtr hMon, IntPtr hdc, ref RECT rc, IntPtr data) {
            MONITORINFOEX mi = new MONITORINFOEX(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
            if (GetMonitorInfo(hMon, ref mi)) {
                DISPLAY_DEVICE dd = new DISPLAY_DEVICE(); dd.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
                if (EnumDisplayDevices(mi.szDevice, 0, ref dd, 1) && dd.DeviceID.IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0) { found = mi.szDevice; count++; }
            }
            return true;
        };
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, cb, IntPtr.Zero);
        GC.KeepAlive(cb);
        return count == 1 ? found : "";
    }
    public static uint GetRefreshHz(string dev) {
        if (string.IsNullOrEmpty(dev)) return 0;
        DEVMODE dm = new DEVMODE(); dm.dmSize = (ushort)Marshal.SizeOf(typeof(DEVMODE));
        return EnumDisplaySettingsEx(dev, -1, ref dm, 0) ? dm.dmDisplayFrequency : 0;
    }
    public static int SetRefreshHz(string dev, uint hz) {
        if (string.IsNullOrEmpty(dev)) return -1;
        DEVMODE dm = new DEVMODE(); dm.dmSize = (ushort)Marshal.SizeOf(typeof(DEVMODE));
        if (!EnumDisplaySettingsEx(dev, -1, ref dm, 0)) return -2;
        dm.dmDisplayFrequency = hz;
        dm.dmFields = 0x00400000 | 0x00080000 | 0x00100000 | 0x00000020; // FREQUENCY | PELSWIDTH | PELSHEIGHT | POSITION
        return ChangeDisplaySettingsEx(dev, ref dm, IntPtr.Zero, 1, IntPtr.Zero); // CDS_UPDATEREGISTRY
    }
    // stop driving one monitor. Not stored as Windows' remembered layout.
    public static int Off(PATH_INFO[] paths, MODE_INFO[] modes, int idx) {
        PATH_INFO[] p2 = (PATH_INFO[])paths.Clone();
        p2[idx].flags &= ~1u;
        int r = SetDisplayConfig((uint)p2.Length, p2, (uint)modes.Length, modes, SDC_USE_SUPPLIED | SDC_APPLY | SDC_ALLOW_CHANGES);
        if (r == 0) return 0;
        PATH_INFO[] p3 = new PATH_INFO[paths.Length - 1];
        for (int i = 0, j = 0; i < paths.Length; i++) if (i != idx) p3[j++] = paths[i];
        return SetDisplayConfig((uint)p3.Length, p3, (uint)modes.Length, modes, SDC_USE_SUPPLIED | SDC_APPLY | SDC_ALLOW_CHANGES);
    }
    // put back an exact layout taken earlier
    public static int Restore(PATH_INFO[] paths, MODE_INFO[] modes) {
        return SetDisplayConfig((uint)paths.Length, paths, (uint)modes.Length, modes, SDC_USE_SUPPLIED | SDC_APPLY | SDC_ALLOW_CHANGES | SDC_SAVE);
    }
    // same as Win+P > Extend: Windows' remembered extended layout for the monitors now connected
    public static int Extend() { return SetDisplayConfigNoList(0, IntPtr.Zero, 0, IntPtr.Zero, SDC_TOPOLOGY_EXTEND | SDC_APPLY); }

    public static byte[] PathsToBytes(PATH_INFO[] a) { return ToBytes(a, Marshal.SizeOf(typeof(PATH_INFO))); }
    public static byte[] ModesToBytes(MODE_INFO[] a) { return ToBytes(a, Marshal.SizeOf(typeof(MODE_INFO))); }
    static byte[] ToBytes(Array a, int sz) {
        byte[] b = new byte[sz * a.Length];
        GCHandle h = GCHandle.Alloc(a, GCHandleType.Pinned);
        try { Marshal.Copy(h.AddrOfPinnedObject(), b, 0, b.Length); } finally { h.Free(); }
        return b;
    }

    // ---------- monitor control channel (DDC/CI): talks to ONE monitor only ----------
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int left, top, right, bottom; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct MONITORINFOEX {
        public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct DISPLAY_DEVICE {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct PHYSICAL_MONITOR {
        public IntPtr hPhysicalMonitor;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szPhysicalMonitorDescription;
    }
    delegate bool MonitorEnumProc(IntPtr hMon, IntPtr hdc, ref RECT rc, IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc cb, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr hMon, ref MONITORINFOEX mi);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string device, uint idx, ref DISPLAY_DEVICE dd, uint flags);
    [DllImport("dxva2.dll", SetLastError = true)] static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMon, out uint n);
    [DllImport("dxva2.dll", SetLastError = true)] static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMon, uint n, [In, Out] PHYSICAL_MONITOR[] arr);
    [DllImport("dxva2.dll", SetLastError = true)] static extern bool DestroyPhysicalMonitors(uint n, [In] PHYSICAL_MONITOR[] arr);
    [DllImport("dxva2.dll", SetLastError = true)] static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr h, byte code, out uint type, out uint cur, out uint max);
    [DllImport("dxva2.dll", SetLastError = true)] static extern bool SetVCPFeature(IntPtr h, byte code, uint val);

    // the desktop monitor whose device path contains match; IntPtr.Zero unless exactly one matches
    public static IntPtr FindMonitor(string match) {
        IntPtr found = IntPtr.Zero; int count = 0;
        MonitorEnumProc cb = delegate(IntPtr hMon, IntPtr hdc, ref RECT rc, IntPtr data) {
            MONITORINFOEX mi = new MONITORINFOEX(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
            if (GetMonitorInfo(hMon, ref mi)) {
                DISPLAY_DEVICE dd = new DISPLAY_DEVICE(); dd.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
                if (EnumDisplayDevices(mi.szDevice, 0, ref dd, 1) && dd.DeviceID.IndexOf(match, StringComparison.OrdinalIgnoreCase) >= 0) { found = hMon; count++; }
            }
            return true;
        };
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, cb, IntPtr.Zero);
        GC.KeepAlive(cb);
        return count == 1 ? found : IntPtr.Zero;
    }
    static bool Open(IntPtr hMon, out PHYSICAL_MONITOR[] pm, out uint n) {
        pm = null;
        if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out n) || n == 0) return false;
        pm = new PHYSICAL_MONITOR[n];
        return GetPhysicalMonitorsFromHMONITOR(hMon, n, pm);
    }
    // current value of one monitor setting, or -1 when the monitor does not answer
    public static long VcpRead(IntPtr hMon, byte code) {
        uint cur, max;
        return VcpReadFull(hMon, code, out cur, out max) ? (long)(cur & 0xFFFF) : -1;
    }
    public static bool VcpReadFull(IntPtr hMon, byte code, out uint cur, out uint max) {
        cur = 0; max = 0;
        PHYSICAL_MONITOR[] pm; uint n;
        if (!Open(hMon, out pm, out n)) return false;
        try {
            uint t;
            return GetVCPFeatureAndVCPFeatureReply(pm[0].hPhysicalMonitor, code, out t, out cur, out max);
        } finally { DestroyPhysicalMonitors(n, pm); }
    }
    public static bool VcpWrite(IntPtr hMon, byte code, uint val) {
        PHYSICAL_MONITOR[] pm; uint n;
        if (!Open(hMon, out pm, out n)) return false;
        try { return SetVCPFeature(pm[0].hPhysicalMonitor, code, val); }
        finally { DestroyPhysicalMonitors(n, pm); }
    }
}
'@

# ---------- small helpers ----------
function Say([string]$m) {
    $line = '{0}  {1}' -f (Get-Date).ToString('HH:mm:ss'), $m
    Write-Host $line
    try { Add-Content -LiteralPath $Log -Value $line -Encoding utf8 } catch { }
}
function Countdown([int]$sec, [string]$what) {
    for ($s = $sec; $s -gt 0; $s -= 5) { Say ('   {0}: {1} s left' -f $what, $s); Start-Sleep -Seconds ([Math]::Min(5, $s)) }
}
function Layout {
    $p = $null; $m = $null
    [Q27Tool]::Query([ref]$p, [ref]$m)
    return @{ paths = $p; modes = $m }
}
function ShowLayout($l, [string]$title) {
    Say $title
    for ($i = 0; $i -lt $l.paths.Length; $i++) { Say ('   [{0}] {1}' -f $i, [Q27Tool]::Describe($l.paths[$i], $l.modes)) }
}
function SaveLayout($l) {
    # same file format as q27-path.ps1, so "q27-path.ps1 -Action On" can put it back if this window is closed mid-run
    $pb = [Q27Tool]::PathsToBytes($l.paths); $mb = [Q27Tool]::ModesToBytes($l.modes)
    [IO.File]::WriteAllBytes($StateFile, [byte[]]([BitConverter]::GetBytes([int]$pb.Length) + $pb + $mb))
}
function DdcRead([int]$code) {
    for ($i = 0; $i -lt 3; $i++) {
        $h = [Q27Tool]::FindMonitor($Match)
        if ($h -ne [IntPtr]::Zero) {
            $v = [Q27Tool]::VcpRead($h, [byte]$code)
            if ($v -ge 0) { return [int]$v }
        }
        Start-Sleep -Milliseconds 400
    }
    return -1
}
function DdcWrite([int]$code, [int]$value) {
    for ($i = 0; $i -lt 3; $i++) {
        $h = [Q27Tool]::FindMonitor($Match)
        if ($h -ne [IntPtr]::Zero -and [Q27Tool]::VcpWrite($h, [byte]$code, [uint32]$value)) { return $true }
        Start-Sleep -Milliseconds 400
    }
    return $false
}
function DdcReadFull([int]$code) {
    for ($i = 0; $i -lt 3; $i++) {
        $h = [Q27Tool]::FindMonitor($Match)
        if ($h -ne [IntPtr]::Zero) {
            [uint32]$cur = 0; [uint32]$max = 0
            if ([Q27Tool]::VcpReadFull($h, [byte]$code, [ref]$cur, [ref]$max)) { return @{ ok = $true; cur = $cur; max = $max } }
        }
        Start-Sleep -Milliseconds 400
    }
    return @{ ok = $false; cur = 0; max = 0 }
}
function ColorInfo($l, [int]$idx) {
    if ($idx -lt 0) { return @{ ok = $false; label = 'none'; val = 0; mode = 0; bpc = 0 } }
    [uint32]$val = 0; [uint32]$mode = 0; [uint32]$bpc = 0
    $r = [Q27Tool]::GetColorInfo($l.paths[$idx], [ref]$val, [ref]$mode, [ref]$bpc)
    if ($r -ne 0) { return @{ ok = $false; label = 'unsupported'; val = 0; mode = 0; bpc = 0 } }
    $modeName = switch ($mode) { 0 { 'SDR' } 1 { 'ACM' } 2 { 'HDR' } default { "mode-$mode" } }
    return @{ ok = $true; label = ('{0} ({1}bpc, flags=0x{2:X})' -f $modeName, $bpc, $val); modeName = $modeName; val = $val; mode = $mode; bpc = $bpc }
}
function DdcFreqText {
    $vf = DdcReadFull 0xAE
    $hf = DdcReadFull 0xAC
    $vs = if ($vf.ok) { ('{0:0.00} Hz' -f ($vf.cur / 100.0)) } else { 'no answer' }
    $hs = if ($hf.ok) { ('{0} Hz' -f (($hf.max * 65536) + $hf.cur)) } else { 'no answer' }
    return ('vfreq = {0}, hfreq = {1}' -f $vs, $hs)
}
$InputNames = @{ 1 = 'VGA'; 3 = 'DVI'; 15 = 'DisplayPort'; 16 = 'DisplayPort 2'; 17 = 'HDMI 1'; 18 = 'HDMI 2' }
$PowerNames = @{ 1 = 'on'; 2 = 'standby'; 3 = 'suspend'; 4 = 'sleep'; 5 = 'off' }
function InputText([int]$v) {
    if ($v -lt 0) { return 'no answer' }
    $k = $v -band 0xFF
    $n = 'unknown'; if ($InputNames.ContainsKey($k)) { $n = $InputNames[$k] }
    return ('{0} (0x{1:X2})' -f $n, $k)
}
function PowerText([int]$v) {
    if ($v -lt 0) { return 'no answer' }
    $k = $v -band 0xFF
    $n = 'unknown'; if ($PowerNames.ContainsKey($k)) { $n = $PowerNames[$k] }
    return ('{0} (0x{1:X2})' -f $n, $k)
}
# What the PC looked like at this run. Power-plan switches, Windows updates, driver updates, ACM and
# refresh-rate changes all disturb this monitor, so each run records them and says what changed.
function PcStateLine($l, [int]$idx) {
    $parts = @()
    try { $cv = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'; $parts += ('windows={0}.{1}' -f $cv.CurrentBuild, $cv.UBR) } catch { $parts += 'windows=?' }
    try {
        $g = @(Get-CimInstance Win32_VideoController | Where-Object { $_.PNPDeviceID -like 'PCI\*' } | ForEach-Object { '{0} {1}' -f $_.Name, $_.DriverVersion })
        $parts += ('graphics=' + ($g -join ' + '))
    } catch { $parts += 'graphics=?' }
    try {
        $pl = (& powercfg.exe /getactivescheme) -join ' '
        if ($pl -match '\((.+)\)') { $parts += ('power-plan=' + $Matches[1]) } else { $parts += 'power-plan=?' }
    } catch { $parts += 'power-plan=?' }
    try {
        $hf = Get-HotFix | Where-Object { $_.InstalledOn } | Sort-Object InstalledOn | Select-Object -Last 1
        $parts += ('last-update={0} {1}' -f $hf.HotFixID, $hf.InstalledOn.ToString('yyyy-MM-dd'))
    } catch { $parts += 'last-update=?' }
    try { $parts += ('boot=' + (Get-CimInstance Win32_OperatingSystem).LastBootUpTime.ToString('yyyy-MM-dd HH:mm')) } catch { $parts += 'boot=?' }
    try {
        $ci = ColorInfo $l $idx
        $parts += ('adv-color=' + $(if ($ci.ok) { $ci.label } else { $ci.label }))
    } catch { $parts += 'adv-color=?' }
    try {
        $dev = [Q27Tool]::FindGdiDevice($Match)
        $hz = [Q27Tool]::GetRefreshHz($dev)
        $parts += ('target-hz=' + $(if ($hz -gt 0) { "${hz}Hz" } else { '?' }))
    } catch { $parts += 'target-hz=?' }
    return ('pc-state | ' + ($parts -join ' | '))
}
function ReportChanges([string]$now) {
    if (-not (Test-Path -LiteralPath $Log)) { return }
    $prev = Get-Content -LiteralPath $Log | Where-Object { $_ -like '*pc-state | *' } | Select-Object -Last 1
    if (-not $prev) { return }
    $prev = $prev.Substring($prev.IndexOf('pc-state | '))
    $old = @{}
    foreach ($kv in ($prev -split ' \| ' | Select-Object -Skip 1)) { $i = $kv.IndexOf('='); if ($i -gt 0) { $old[$kv.Substring(0, $i)] = $kv.Substring($i + 1) } }
    $any = $false
    foreach ($kv in ($now -split ' \| ' | Select-Object -Skip 1)) {
        $i = $kv.IndexOf('='); if ($i -le 0) { continue }
        $k = $kv.Substring(0, $i); $v = $kv.Substring($i + 1)
        if ($old.ContainsKey($k) -and $old[$k] -ne $v) { Say ('   CHANGED since the last run: {0}: {1}  ->  {2}' -f $k, $old[$k], $v); $any = $true }
    }
    if (-not $any) { Say '   PC state: nothing changed since the last run' }
}
function AskBack {
    if ($NoAsk) { return $null }
    while ($true) {
        $a = Read-Host '  Is the picture back on the monitor? Type Y or N, then Enter'
        if ($a -match '^\s*[yY]') { return $true }
        if ($a -match '^\s*[nN]') { return $false }
    }
}

# ---------- the two resets ----------
function HandsFreeRound {
    $saved = Layout
    SaveLayout $saved

    Say 'step 1 of 4: telling the monitor to sleep'
    $sent = DdcWrite 0xD6 4
    Start-Sleep -Seconds 3
    Say ('   command {0}; the monitor reports power = {1}' -f $(if ($sent) { 'sent' } else { 'NOT accepted' }), (PowerText (DdcRead 0xD6)))
    Countdown ([Math]::Max(0, $SleepSeconds - 3)) 'monitor asleep, picture still being sent'

    Say 'step 2 of 4: the PC stops sending the picture'
    $now = Layout
    $i = [Q27Tool]::Find($now.paths, $Match)
    if ($i -lt 0) { Say '   the monitor already left the desktop by itself; nothing to switch off' }
    else { Say ('   OFF result code {0} (0 = done)' -f [Q27Tool]::Off($now.paths, $now.modes, $i)) }
    Countdown $GapSeconds 'no picture being sent'

    Say 'step 3 of 4: the PC sends the picture again'
    $r = [Q27Tool]::Restore($saved.paths, $saved.modes)
    Say "   ON (saved layout put back) result code $r (0 = done)"
    if ($r -ne 0) { Say ('   EXTEND result code {0} (0 = done)' -f [Q27Tool]::Extend()) }
    Countdown $SettleSeconds 'picture being sent, monitor still asleep'

    Say 'step 4 of 4: telling the monitor to wake'
    $sent = DdcWrite 0xD6 1
    Start-Sleep -Seconds 8
    Say ('   command {0}; the monitor reports power = {1}' -f $(if ($sent) { 'sent' } else { 'NOT accepted' }), (PowerText (DdcRead 0xD6)))

    $end = Layout
    if ([Q27Tool]::Find($end.paths, $Match) -lt 0) {
        Say '   the monitor is missing from the desktop; putting the saved layout back once more'
        Say ('   ON result code {0} (0 = done)' -f [Q27Tool]::Restore($saved.paths, $saved.modes))
        Start-Sleep -Seconds 3
        $end = Layout
    }
    ShowLayout $end 'displays Windows is driving at the end:'
}
function PrepareForReset {
    $origHz = 0
    $l = Layout
    $i = [Q27Tool]::Find($l.paths, $Match)
    if ($i -lt 0) { return $origHz }

    # 1. Disable Windows Auto Color Management (ACM) if active on this monitor
    $ci = ColorInfo $l $i
    if ($ci.ok -and ($ci.mode -eq 1 -or (($ci.val -band 0x80) -ne 0))) {
        Say ('step 0: Windows Auto Color Management is ON ({0}); disabling it on this monitor' -f $ci.label)
        $r = [Q27Tool]::DisableAcm($l.paths[$i])
        Start-Sleep -Seconds 1
        $l2 = Layout
        $ci2 = ColorInfo $l2 ([Q27Tool]::Find($l2.paths, $Match))
        Say ('   ACM off result code {0} (0 = done); adv-color is now {1}' -f $r, $ci2.label)
    }

    # 2. Drop >60 Hz displays to 60 Hz for recovery (144 Hz failed 6/6 on 2026-12-11; 60 Hz succeeded)
    if (-not $KeepHz) {
        $dev = [Q27Tool]::FindGdiDevice($Match)
        $hz = [Q27Tool]::GetRefreshHz($dev)
        if ($hz -gt 65) {
            $origHz = [int]$hz
            Say ('step 0: monitor is at {0} Hz; dropping to 60 Hz for the reset (pass -KeepHz to skip)' -f $origHz)
            $r = [Q27Tool]::SetRefreshHz($dev, 60)
            Start-Sleep -Seconds 3
            Say ('   60 Hz switch result code {0} (0 = done); monitor now at {1} Hz' -f $r, [Q27Tool]::GetRefreshHz($dev))
        }
    }
    return $origHz
}
function OfferRestoreHz([int]$origHz, $pictureBack) {
    if ($origHz -le 65) { return }
    if ($NoAsk) {
        Say ('   leaving monitor at 60 Hz (unattended run; was {0} Hz before reset)' -f $origHz)
        return
    }
    if ($pictureBack -ne $true) { return }
    $a = Read-Host ("  Switch refresh rate back to $origHz Hz now (keeping ACM off)? Type Y or N, then Enter")
    if ($a -match '^\s*[yY]') {
        $dev = [Q27Tool]::FindGdiDevice($Match)
        $r = [Q27Tool]::SetRefreshHz($dev, [uint32]$origHz)
        Start-Sleep -Seconds 2
        Say ('   restore {0} Hz result code {1} (0 = done); monitor now at {2} Hz' -f $origHz, $r, [Q27Tool]::GetRefreshHz($dev))
    } else {
        Say '   keeping monitor at 60 Hz'
    }
}
function ButtonRound {
    $saved = Layout
    SaveLayout $saved
    $i = [Q27Tool]::Find($saved.paths, $Match)
    if ($i -lt 0) { Say "no driven display matches '$Match'; nothing done"; return }
    Write-Host ''
    Write-Host '  ----------------------------------------------------------'
    Write-Host "   The PC will stop sending the picture for $GapSeconds seconds."
    Write-Host '   GET READY TO DO THIS AS SOON AS THE COUNTDOWN STARTS:'
    Write-Host '     1. Press the monitor power button OFF'
    Write-Host '     2. Count to three'
    Write-Host '     3. Press the monitor power button ON'
    Write-Host '     4. Hands off'
    Write-Host '  ----------------------------------------------------------'
    Write-Host ''
    for ($p = 4; $p -gt 0; $p--) { Say "   get ready: stopping picture in $p s..."; Start-Sleep -Seconds 1 }
    Say ('OFF result code {0} (0 = done)' -f [Q27Tool]::Off($saved.paths, $saved.modes, $i))
    Countdown $GapSeconds 'no picture being sent (button off, count to three, on)'
    Say ('ON (saved layout put back) result code {0} (0 = done)' -f [Q27Tool]::Restore($saved.paths, $saved.modes))
    Start-Sleep -Seconds 3
    ShowLayout (Layout) 'displays Windows is driving at the end:'
}

# ---------- start ----------
$chk = [Q27Tool]::SizeCheck()
if ($chk -ne 'ok') { Say "STOP: internal check failed ($chk). Nothing was changed."; exit 2 }

Say ('==== Q27 reset  {0}  action={1}  monitor={2} ====' -f (Get-Date).ToString('yyyy-MM-dd'), $Action, $Match)
$l = Layout
$idx = [Q27Tool]::Find($l.paths, $Match)
$pc = PcStateLine $l $idx
ReportChanges $pc
Say $pc
ShowLayout $l 'displays Windows is driving now:'

if ($Action -eq 'Show') {
    if ($idx -lt 0) { Say "no driven display matches '$Match'" }
    else {
        Say ('the monitor says: input = {0}, power = {1}, {2}' -f (InputText (DdcRead 0x60)), (PowerText (DdcRead 0xD6)), (DdcFreqText))
    }
    Say 'look only: nothing was changed'
    exit 0
}

if ($idx -lt 0) {
    $present = @(Get-PnpDevice -Class Monitor -PresentOnly -ErrorAction SilentlyContinue | Where-Object { $_.InstanceId -like "*$Match*" }).Count -gt 0
    if (-not $present) { Say "Windows does not see any monitor matching '$Match' (is it switched on?). Nothing was changed."; exit 1 }
    Say 'The monitor is connected but is not part of the desktop. Asking Windows to extend the desktop to it (same as Win+P > Extend).'
    Say ('EXTEND result code {0} (0 = done)' -f [Q27Tool]::Extend())
    Start-Sleep -Seconds 5
    $l = Layout
    ShowLayout $l 'displays Windows is driving now:'
    $idx = [Q27Tool]::Find($l.paths, $Match)
    if ($idx -lt 0) { Say 'The monitor is still not part of the desktop. Stopping here; nothing else was changed.'; exit 1 }
}

$OrigHz = PrepareForReset
$l = Layout
$idx = [Q27Tool]::Find($l.paths, $Match)

if ($Action -eq 'Button') {
    ButtonRound
    $back = AskBack
    if ($null -ne $back) { Say ('RESULT (answer typed by the person at the PC): method = button, picture back = {0}' -f $(if ($back) { 'YES' } else { 'NO' })) }
    OfferRestoreHz $OrigHz $back
    exit 0
}

# Fix
$in = DdcRead 0x60
if ($in -lt 0) {
    Say 'The monitor does not answer on its control channel (DDC/CI).'
    Say '   Either DDC/CI is switched off in the monitor menu (Extra > DDC/CI), or the monitor is listening to a'
    Say '   different input (monitor menu: Extra > Input Select). Falling back to the reset that needs the power button.'
    ButtonRound
    $back = AskBack
    if ($null -ne $back) { Say ('RESULT (answer typed by the person at the PC): method = button, picture back = {0}' -f $(if ($back) { 'YES' } else { 'NO' })) }
    OfferRestoreHz $OrigHz $back
    exit 0
}
Say ('the monitor says: input = {0}, power = {1}, {2}' -f (InputText $in), (PowerText (DdcRead 0xD6)), (DdcFreqText))

# Input check. Windows knows which kind of socket it drives; 10 = DisplayPort. With Input Select on "Auto" the
# monitor can wander to an HDMI input and stay there.
if ([Q27Tool]::Technology($l.paths, $idx) -eq 10 -and ($in -band 0xFF) -ne 0x0F) {
    Say ('The PC drives this monitor over DisplayPort, but the monitor is listening to {0}. Switching it to DisplayPort.' -f (InputText $in))
    $sent = DdcWrite 0x60 0x0F
    Start-Sleep -Seconds 5
    Say ('   command {0}; the monitor now says input = {1}' -f $(if ($sent) { 'sent' } else { 'NOT accepted' }), (InputText (DdcRead 0x60)))
}

HandsFreeRound
Say 'Hands-free reset finished.'
$back = AskBack
if ($null -eq $back) { Say 'Not asked (unattended run). Look at the monitor: no script can see whether the picture is on.'; OfferRestoreHz $OrigHz $null; exit 0 }
Say ('RESULT (answer typed by the person at the PC): method = hands-free, picture back = {0}' -f $(if ($back) { 'YES' } else { 'NO' }))
if ($back) {
    OfferRestoreHz $OrigHz $true
} else {
    $a = Read-Host '  Try the older reset now? It needs you to press the monitor power button. Type Y or N, then Enter'
    if ($a -match '^\s*[yY]') {
        ButtonRound
        $back = AskBack
        Say ('RESULT (answer typed by the person at the PC): method = button, picture back = {0}' -f $(if ($back) { 'YES' } else { 'NO' }))
        if ($back) { OfferRestoreHz $OrigHz $true }
        else { Write-Host '  Still black: use the plug-pull method in README.md, section 5c.' }
    }
}
