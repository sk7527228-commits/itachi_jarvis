using System.Runtime.InteropServices;

namespace Itachi.Service;

/// <summary>Plain facts about this PC, read only: what it is, how much memory it is using, and how much room each drive has.</summary>
public static class PcInfo
{
    [DllImport("kernel32.dll")] static extern uint GetTickCount64();

    public static string Report()
    {
        var up = TimeSpan.FromMilliseconds(GetTickCount64());
        var lines = new List<string>
        {
            $"System: {Environment.OSVersion.VersionString}",
            $"Processors: {Environment.ProcessorCount}",
            $"Memory in use: {Environment.WorkingSet / 1_073_741_824.0:0.00} GB",
            $"Uptime: {up.Days} days, {up.Hours} hours, {up.Minutes} minutes",
        };
        foreach (var d in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady))
            lines.Add($"{d.Name}: {d.TotalFreeSpace / 1_073_741_824.0:0.00} of {d.TotalSize / 1_073_741_824.0:0.00} GB free");
        return string.Join("\n", lines);
    }
}
