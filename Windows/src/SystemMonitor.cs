using System;
using System.Linq;
using System.Management;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32;

namespace NotchHub;

public sealed record LastCharge(DateTime Date, int Percent);

/// Battery, CPU and RAM readings. Battery details come from WMI, which some PCs do not fill in;
/// anything Windows does not share is shown as "—".
public sealed class SystemMonitor
{
    public static SystemMonitor Shared { get; } = new();
    public event Action? Changed;

    public bool HasBattery { get; private set; }
    public int BatteryPercent { get; private set; }
    public bool OnPower { get; private set; }
    public bool IsCharging { get; private set; }
    public int? MinutesRemaining { get; private set; }
    public int? CycleCount { get; private set; }
    public int? HealthPercent { get; private set; }
    public int? CurrentMWh { get; private set; }
    public int? FullChargeMWh { get; private set; }
    public double? BatteryTemp { get; private set; }
    public LastCharge? LastCharge { get; private set; }

    public double CpuUsage { get; private set; }
    public double? CpuTemp { get; private set; }
    public string CpuName { get; } = ReadCpuName();
    /// Processor cores; the number of logical processors until the physical cores are known
    public int Cores { get; private set; } = Environment.ProcessorCount;
    public ulong MemUsed { get; private set; }
    public ulong MemTotal { get; private set; }

    readonly DispatcherTimer fast = new() { Interval = TimeSpan.FromSeconds(2) };
    readonly DispatcherTimer watch = new() { Interval = TimeSpan.FromSeconds(10) };
    (ulong busy, ulong total)? lastTicks;
    DateTime lastWmi = DateTime.MinValue;
    bool wmiBusy;
    bool? wasOnPower;

    SystemMonitor()
    {
        var s = AppSettings.S;
        if (s.LastUnplugDate is DateTime d) LastCharge = new LastCharge(d, s.LastUnplugPercent);
        fast.Tick += (_, _) => Refresh();
        // Always watches the charger, even with the panel closed, to remember when it was unplugged
        watch.Tick += (_, _) => ReadPower();
        watch.Start();
        var ui = Dispatcher.CurrentDispatcher;
        // Raised on another thread, so hop back to the UI thread
        SystemEvents.PowerModeChanged += (_, e) =>
        {
            if (e.Mode == PowerModes.StatusChange) ui.BeginInvoke(() => { ReadPower(); Changed?.Invoke(); });
        };
        Refresh();
        // Physical cores come from WMI, off the UI thread
        Task.Run(() =>
        {
            try
            {
                using var q = new ManagementObjectSearcher("SELECT NumberOfCores FROM Win32_Processor");
                int n = q.Get().Cast<ManagementObject>().Sum(o => Convert.ToInt32(o["NumberOfCores"] ?? 0));
                if (n > 0) ui.BeginInvoke(() => Cores = n);
            }
            catch { /* keeps the logical count */ }
        });
    }

    /// Fast refreshes while the panel is open
    public void Start() { Refresh(); fast.Start(); }
    public void Stop() => fast.Stop();

    public void Refresh()
    {
        ReadPower();
        CpuUsage = ReadCpu();
        ReadMemory();
        if (DateTime.Now - lastWmi > TimeSpan.FromSeconds(15)) ReadWmiAsync();
        Changed?.Invoke();
    }

    void ReadPower()
    {
        if (Demo.Active)
        {
            // A sample battery: the build machines that draw the README pictures have none
            HasBattery = true; BatteryPercent = 76; OnPower = false; IsCharging = false; MinutesRemaining = 4 * 60 + 20;
            CycleCount = 112; HealthPercent = 97; CurrentMWh = 41_800; FullChargeMWh = 55_000; BatteryTemp = 31;
            LastCharge = new LastCharge(DateTime.Now.AddHours(-2), 100);
            return;
        }
        if (!Native.GetSystemPowerStatus(out var st)) return;
        HasBattery = st.BatteryFlag != 128 && st.BatteryFlag != 255 && st.BatteryLifePercent <= 100;
        BatteryPercent = Math.Min(100, (int)st.BatteryLifePercent);
        OnPower = st.ACLineStatus == 1;
        IsCharging = (st.BatteryFlag & 8) != 0;
        if (!OnPower && st.BatteryLifeTime > 0) MinutesRemaining = st.BatteryLifeTime / 60;
        else if (!OnPower) MinutesRemaining = null;

        if (wasOnPower == true && !OnPower && HasBattery)
        {
            LastCharge = new LastCharge(DateTime.Now, BatteryPercent);
            AppSettings.S.LastUnplugDate = LastCharge.Date;
            AppSettings.S.LastUnplugPercent = LastCharge.Percent;
            AppSettings.S.Save();
        }
        wasOnPower = OnPower;
    }

    double ReadCpu()
    {
        if (!Native.GetSystemTimes(out var idle, out var kernel, out var user)) return CpuUsage;
        // Kernel time includes idle time
        ulong total = kernel.Value + user.Value;
        ulong busy = total - idle.Value;
        var last = lastTicks;
        lastTicks = (busy, total);
        if (last is not { } l || total <= l.total) return CpuUsage;
        return (double)(busy - l.busy) / (total - l.total) * 100;
    }

    void ReadMemory()
    {
        var m = new Native.MEMORYSTATUSEX { dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf<Native.MEMORYSTATUSEX>() };
        if (!Native.GlobalMemoryStatusEx(ref m)) return;
        MemTotal = m.ullTotalPhys;
        MemUsed = m.ullTotalPhys - m.ullAvailPhys;
    }

    /// WMI is slow, so it is read in the background every 15 seconds.
    void ReadWmiAsync()
    {
        if (wmiBusy || Demo.Active) return;
        wmiBusy = true;
        lastWmi = DateTime.Now;
        var dispatcher = Dispatcher.CurrentDispatcher;
        Task.Run(() =>
        {
            int? remaining = Wmi<uint>(@"root\WMI", "BatteryStatus", "RemainingCapacity");
            int? full = Wmi<uint>(@"root\WMI", "BatteryFullChargedCapacity", "FullChargedCapacity");
            int? design = Wmi<uint>(@"root\WMI", "BatteryStaticData", "DesignedCapacity");
            int? cycles = Wmi<uint>(@"root\WMI", "BatteryCycleCount", "CycleCount");
            int? toFull = Wmi<uint>(@"root\CIMV2", "Win32_Battery", "TimeToFullCharge");
            // Both are in tenths of a kelvin. Windows usually shares these only with administrators.
            double? battTemp = Kelvin(Wmi<uint>(@"root\WMI", "BatteryTemperature", "Temperature"));
            double? cpuTemp = Kelvin(Wmi<uint>(@"root\WMI", "MSAcpi_ThermalZoneTemperature", "CurrentTemperature"));
            dispatcher.BeginInvoke(() =>
            {
                CurrentMWh = remaining > 0 ? remaining : null;
                FullChargeMWh = full > 0 ? full : null;
                CycleCount = cycles > 0 ? cycles : null;
                HealthPercent = full > 0 && design > 0 ? Math.Min(100, (int)Math.Round(100.0 * full.Value / design.Value)) : null;
                BatteryTemp = battTemp;
                CpuTemp = cpuTemp;
                if (IsCharging) MinutesRemaining = toFull is > 0 and < 6000 ? toFull : null;
                wmiBusy = false;
                Changed?.Invoke();
            });
        });
    }

    static double? Kelvin(int? tenths) => tenths is > 2000 and < 4500 ? tenths.Value / 10.0 - 273.15 : null;

    static int? Wmi<T>(string scope, string cls, string prop)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(scope, $"SELECT {prop} FROM {cls}");
            foreach (var o in searcher.Get().Cast<ManagementObject>())
            {
                var v = o[prop];
                if (v != null) return Convert.ToInt32(v);
            }
        }
        catch { /* not supported on this PC, or needs administrator rights */ }
        return null;
    }

    static string ReadCpuName()
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            var name = (k?.GetValue("ProcessorNameString") as string ?? "").Trim();
            foreach (var junk in new[] { "(R)", "(TM)", "(tm)", " CPU", " Processor", "with Radeon Graphics" })
                name = name.Replace(junk, "");
            int at = name.IndexOf('@');
            if (at > 0) name = name[..at];
            return string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
        catch { return "Processor"; }
    }
}
