using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace LegendQuest;

/// <summary>
/// Frame timing for the proof run. Records how long each frame's update and draw took, by part of
/// the run and top screen, and writes frame-times.txt at the end. Shows whether the game keeps up
/// (16.7 ms per frame at 60 fps) and which screens stall.
/// </summary>
/// <remarks>
/// The run goes as fast as it can, not at 60 fps, so a frame's time is just its work. Menu figures
/// are composed synchronously in the run (PartCatalog.Synchronous) but off the main thread in play,
/// so slow creation-screen frames here don't happen for the player.
/// </remarks>
public partial class LegendQuestGame
{
    /// <summary>Frame budget at 60 fps, in ms.</summary>
    private const double FrameBudgetMs = 1000.0 / 60.0;

    /// <summary>How many of the slowest frames the report lists.</summary>
    private const int SlowestListed = 30;

    private readonly Stopwatch _frameWatch = new();

    /// <summary>Timing notes from Note in a proof run: frame, what, and how long.</summary>
    private static readonly List<(int Frame, string What, double Ms)> Notes = new();
    private static int _notingFrame;
    private static bool _noting;

    /// <summary>In a proof run, records how long something took this frame, for the slow-frame breakdown in frame-times.txt.</summary>
    /// <param name="what">What it was.</param>
    /// <param name="ms">How long it took, in ms.</param>
    public static void Note(string what, double ms)
    {
        if (_noting) Notes.Add((_notingFrame, what, ms));
    }

    /// <summary>In a proof run, records how long since a Stopwatch timestamp, if it was a millisecond or more.</summary>
    /// <param name="what">What it was.</param>
    /// <param name="since">Stopwatch.GetTimestamp() from when it started.</param>
    public static void NoteSince(string what, long since)
    {
        if (!_noting) return;
        double ms = Stopwatch.GetElapsedTime(since).TotalMilliseconds;
        if (ms >= 1.0) Notes.Add((_notingFrame, what, ms));
    }

    private readonly List<(int Frame, string Stage, string Screen, double Ms)> _frameTimes = new();

    /// <summary>The garbage collector's total pause time and full collections when the frame started, and how long its update took.</summary>
    private System.TimeSpan _pausedAtStart;
    private int _fullAtStart;
    private double _updateMs;

    /// <summary>Starts timing a frame in a proof run.</summary>
    private void StartFrameTime()
    {
        if (ProofDirectory is null) return;
        _noting = true;
        _pausedAtStart = System.GC.GetTotalPauseDuration();
        _fullAtStart = System.GC.CollectionCount(2);
        _frameWatch.Restart();
    }

    /// <summary>Marks where the frame's update ends and its draw starts.</summary>
    private void MarkFrameDraw() => _updateMs = _frameWatch.Elapsed.TotalMilliseconds;

    /// <summary>Stops timing a frame once it's drawn and records it, with its update, draw and garbage collection times if it was slow.</summary>
    private void EndFrameTime()
    {
        if (ProofDirectory is null || !_frameWatch.IsRunning) return;
        _frameWatch.Stop();
        StateManagement.GameScreen[] screens = _screenManager.GetScreens();
        string top = screens.Length > 0 ? screens[^1].GetType().Name : "none";
        double ms = _frameWatch.Elapsed.TotalMilliseconds;
        _frameTimes.Add((_proofFrame, _proofStage.ToString(), top, ms));
        if (ms > FrameBudgetMs)
        {
            Notes.Add((_proofFrame, "= update", _updateMs));
            Notes.Add((_proofFrame, "= draw", ms - _updateMs));
            double paused = (System.GC.GetTotalPauseDuration() - _pausedAtStart).TotalMilliseconds;
            int full = System.GC.CollectionCount(2) - _fullAtStart;
            if (paused >= 1.0) Notes.Add((_proofFrame, $"= garbage collection ({full} full)", paused));
        }
        _notingFrame = _proofFrame + 1;
    }

    /// <summary>Writes frame-times.txt: per part of the run, frame count, typical, 95th percentile, slowest and over-budget count, then the slowest frames overall.</summary>
    private void WriteFrameTimes()
    {
        if (_frameTimes.Count == 0) return;
        var report = new StringBuilder();
        CultureInfo c = CultureInfo.InvariantCulture;
        report.AppendLine("Frame times in the proof run (update + draw, ms). A frame at 60 a second has " + FrameBudgetMs.ToString("0.0", c) + " ms.");
        report.AppendLine();
        report.AppendLine("part of the run           frames   median    p95      max   over budget");
        foreach (var stage in _frameTimes.GroupBy(f => f.Stage))
        {
            double[] ms = stage.Select(f => f.Ms).OrderBy(v => v).ToArray();
            int over = ms.Count(v => v > FrameBudgetMs);
            report.AppendLine(string.Format(c, "{0,-24} {1,7} {2,8:0.0} {3,8:0.0} {4,8:0.0} {5,8}", stage.Key, ms.Length,
                ms[ms.Length / 2], ms[(int)(ms.Length * 0.95)], ms[^1], over));
        }
        report.AppendLine();
        report.AppendLine("The slowest frames:");
        foreach (var f in _frameTimes.OrderByDescending(f => f.Ms).Take(SlowestListed))
        {
            report.AppendLine(string.Format(c, "  {0,8:0.0} ms  frame {1,6}  {2,-20} {3}", f.Ms, f.Frame, f.Stage, f.Screen));
            foreach (var n in Notes.Where(n => n.Frame == f.Frame))
                report.AppendLine(string.Format(c, "             {0,8:0.0} ms  {1}", n.Ms, n.What));
        }
        File.WriteAllText(Path.Combine(ProofDirectory, "frame-times.txt"), report.ToString());
    }
}
