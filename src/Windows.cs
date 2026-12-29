using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using Microsoft.Win32;

namespace ZeroPet;
public static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Box
    {
        public int L, T, R, B; public readonly DR Rect => DR.FromLTRB(L, T, R, B);
    }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out Box rc);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr z, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder name, int len);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern nint GetLong(nint h, int key);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern nint SetLong(nint h, int key, nint val);
    public static nint Handle(Window window) => new WindowInteropHelper(window).Handle;
    public static DR Bounds(Window w)
    {
        GetWindowRect(Handle(w), out var box);
        return box.Rect;
    }
    public static void Place(Window w, int x, int y) => SetWindowPos(Handle(w), 0, x, y, 0, 0, 0x15);
    public static void ToolWindow(Window w, bool through)
    {
        var h = Handle(w);
        var style = GetLong(h, -20) | 0x80;
        SetLong(h, -20, through ? style | 0x20 : style & ~0x20);
    }
    public static bool Fullscreen(Window pet, Window? panel)
    {
        var h = GetForegroundWindow();
        if (h == 0 || h == Handle(pet) || h == GetDesktopWindow() || h == GetShellWindow() || (panel != null && h == Handle(panel)))
            return false;
        if (!GetWindowRect(h, out var r))
            return false;
        DR area = WF.Screen.FromHandle(Handle(pet)).Bounds;
        if (!r.Rect.Contains(area))
            return false;
        var name = new System.Text.StringBuilder(128);
        GetClassName(h, name, 128);
        return name.ToString() is not ("WorkerW" or "Progman" or "Shell_TrayWnd");
    }
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool AutoRun()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue("ZeroPet") is string value && value.Contains(Environment.ProcessPath!, StringComparison.OrdinalIgnoreCase);
    }
    public static void AutoRun(bool yes)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (yes)
            key.SetValue("ZeroPet", "\"" + Environment.ProcessPath + "\" --startup");
        else
            key.DeleteValue("ZeroPet", false);
    }
}

public sealed class Meter
{
    [StructLayout(LayoutKind.Sequential)]
    struct MemoryInfo
    {
        public uint Length, Load;
        public ulong Total, Free, Page, PageFree, Virtual, VirtualFree, Extra;
    }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryInfo info);
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);
    ulong prevIdle, prevTotal;
    long prevRecv, prevSent, prevTime;
    public int Cpu, Memory, Disk;
    public string RamText = "正在读取", DiskText = "正在读取", NetText = "正在读取", PowerText = "外接电源";
    public int Power = -1;
    public bool Charging;
    public string Summary => $"CPU {Cpu}%  ·  内存 {Memory}%  ·  " + PowerText;
    static string Rate(double r) => r > 1048576 ? $"{r / 1048576:F1} MB/s" : $"{r / 1024:F0} KB/s";
    public void Read(bool extra = true)
    {
        if (GetSystemTimes(out ulong idle, out ulong kernel, out ulong user))
        {
            ulong total = kernel + user;
            if (prevTotal != 0 && total > prevTotal)
                Cpu = (int)Clamp(Round(100 - 100.0 * (idle - prevIdle) / (total - prevTotal)), 0, 100);
            prevIdle = idle;
            prevTotal = total;
        }
        MemoryInfo m = new()
        {
            Length = (uint)Marshal.SizeOf<MemoryInfo>()
        };
        if (GlobalMemoryStatusEx(ref m))
        {
            Memory = (int)m.Load;
            RamText = $"{(m.Total - m.Free) / 1073741824d:F1} / {m.Total / 1073741824d:F1} GB";
        }
        var ps = WF.SystemInformation.PowerStatus;
        bool battery = ps.BatteryChargeStatus != WF.BatteryChargeStatus.Unknown && !ps.BatteryChargeStatus.HasFlag(WF.BatteryChargeStatus.NoSystemBattery);
        Power = battery ? (int)Round(100 * ps.BatteryLifePercent) : -1;
        Charging = ps.PowerLineStatus == WF.PowerLineStatus.Online;
        PowerText = !battery ? "未检测到电池" : $"{(Charging ? "已接电" : "电池")} {Power}%";
        if (!extra)
            return;
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
            Disk = (int)Round(100 - 100d * drive.AvailableFreeSpace / drive.TotalSize);
            DiskText = $"{drive.Name[..2]} 可用 {drive.AvailableFreeSpace / 1073741824d:F1} / {drive.TotalSize / 1073741824d:F0} GB";
        }
        catch (IOException) { DiskText = "暂时无法获取"; }
        try
        {
            var nets = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211).Select(n => n.GetIPStatistics()).ToList();
            long recv = nets.Sum(n => n.BytesReceived), sent = nets.Sum(n => n.BytesSent), now = Environment.TickCount64;
            if (prevTime > 0 && prevTime < now)
            {
                double sec = (now - prevTime) / 1000d;
                NetText = "↓ " + Rate(Max(0, recv - prevRecv) / sec) + "    ↑ " + Rate(Max(0, sent - prevSent) / sec);
            }
            prevTime = now;
            prevRecv = recv;
            prevSent = sent;
        }
        catch (NetworkInformationException) { NetText = "暂无连接"; }
    }
}

public sealed class Speaker : IDisposable
{
    dynamic? voice;
    public bool Say(string text)
    {
        try
        {
            if (voice == null)
            {
                var type = Type.GetTypeFromProgID("SAPI.SpVoice");
                if (type == null)
                    return false;
                voice = Activator.CreateInstance(type);
                if (voice == null)
                    return false;
                dynamic zh = voice.GetVoices("Language=804");
                if (zh.Count == 0)
                {
                    Dispose();
                    return false;
                }
                voice.Voice = zh.Item(0);
                voice.Rate = 1;
                voice.Volume = 78;
            }
            voice.Speak(text, 19); // Async, purge old utterance, always plain text
            return true;
        }
        catch (Exception) { Dispose(); return false; }
    }
    public void Dispose()
    {
        if (voice != null)
        {
            try
            {
                voice.Speak("", 3);
                Marshal.FinalReleaseComObject(voice);
            }
            catch { }
            voice = null;
        }
    }
}
