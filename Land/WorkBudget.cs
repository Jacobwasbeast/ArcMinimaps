using System.Diagnostics;
using ConsolesForever.Platform;

namespace ArcMinimaps.Land;

internal readonly struct WorkBudget
{
    private const long MicrosecondsPerSecond = 1000000;
    private readonly long _end;

    private WorkBudget(int microseconds)
    {
        _end = Stopwatch.GetTimestamp() + Stopwatch.Frequency * microseconds / MicrosecondsPerSecond;
    }

    internal bool Spent => Stopwatch.GetTimestamp() >= _end;

    internal static bool SlowDevice => GamePlatform.PerformanceLimits.LowPerformanceMode;

    internal static WorkBudget Start(int microseconds) => new(microseconds);
}
