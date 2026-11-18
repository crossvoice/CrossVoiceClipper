using System.Diagnostics;

namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>GPU memory a process uses, from Windows' «GPU Process Memory» counters (the figure
/// Task Manager shows). It works for any GPU API, so it does not depend on the vendor.</summary>
internal static class ProcessGpuMemory
{
    public static long? Read(int processId)
    {
        try
        {
            var category = new PerformanceCounterCategory("GPU Process Memory");
            long total = 0;
            var found = false;
            foreach (var instance in category.GetInstanceNames().Where(n => n.StartsWith($"pid_{processId}_", StringComparison.Ordinal)))
            {
                using var dedicated = new PerformanceCounter("GPU Process Memory", "Dedicated Usage", instance, true);
                total += dedicated.RawValue;
                found = true;
            }
            return found ? total : null;
        }
        catch (Exception ex) when (ex is InvalidOperationException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}
