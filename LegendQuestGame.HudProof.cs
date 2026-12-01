using System.Collections.Generic;
using System.IO;
using LegendQuest.Components.Realtime;

namespace LegendQuest;

/// <summary>
/// Hud stage of the proof run: draws the real-time HUD from fake data over a room in each of
/// HudPreviewScreen's states, plus a contact sheet of its icons.
/// </summary>
/// <remarks>
/// Run alone with <c>--proof &lt;dir&gt; Hud</c>. It starts at this stage instead of the menus, saves
/// hud-fight.png, hud-card.png, hud-reach.png, hud-boss.png, hud-icons-1.png and so on, writes its
/// HUD math checks to hud-checks.txt, and quits. Each state gets a few frames first so bar lag,
/// the glint and pulses are partway through like in play.
/// </remarks>
public partial class LegendQuestGame
{
    /// <summary>Frames each state gets before its picture. The boss glint starts the frame before, since frames between pictures aren't evenly spaced in game time.</summary>
    private const int HudSettle = 20;

    /// <summary>The preview screen, once it's open.</summary>
    private HudPreviewScreen _hudPreview;

    /// <summary>Which picture is next: the state and the frame its picture is on.</summary>
    private int _hudStep;
    private int _hudFrames;

    /// <summary>Starts the run at the Hud stage when that part is asked for.</summary>
    private void BeginHudProof()
    {
        if (ProofLast == ProofStage.Hud) _proofStage = ProofStage.Hud;
    }

    /// <summary>One frame of the Hud stage: opens the preview, then steps through its states and icon pages.</summary>
    private string ProofHud()
    {
        if (_hudPreview is null)
        {
            _hudPreview = new HudPreviewScreen(HudPreviewScreen.Shot.Fight);
            _screenManager.AddScreen(_hudPreview);
            _hudFrames = 0;
            List<string> problems = _hudPreview.Check();
            Directory.CreateDirectory(ProofDirectory);
            File.WriteAllLines(Path.Combine(ProofDirectory, "hud-checks.txt"), problems.Count == 0 ? new[] { "Every check passed." } : problems);
            return null;
        }

        int pages = _hudPreview.Pages;
        (HudPreviewScreen.Shot shot, int page, string file, int settle)[] steps = Steps(pages);
        if (_hudStep >= steps.Length)
        {
            _proofStage = ProofStage.Done;
            return null;
        }

        (HudPreviewScreen.Shot state, int pageOf, string name, int wait) = steps[_hudStep];
        if (_hudFrames == 0) _hudPreview.Show(state, pageOf);
        if (state == HudPreviewScreen.Shot.Boss && _hudFrames == wait - 2) _hudPreview.CatchGlint();
        if (++_hudFrames < wait) return null;

        _hudStep++;
        _hudFrames = 0;
        return name;
    }

    /// <summary>The Hud stage's pictures in order: each state, then each icon page.</summary>
    private static (HudPreviewScreen.Shot, int, string, int)[] Steps(int pages)
    {
        var steps = new (HudPreviewScreen.Shot, int, string, int)[4 + pages];
        steps[0] = (HudPreviewScreen.Shot.Fight, 0, "hud-fight.png", HudSettle);
        steps[1] = (HudPreviewScreen.Shot.Card, 0, "hud-card.png", HudSettle);
        steps[2] = (HudPreviewScreen.Shot.Reach, 0, "hud-reach.png", HudSettle);
        steps[3] = (HudPreviewScreen.Shot.Boss, 0, "hud-boss.png", HudSettle);
        for (int i = 0; i < pages; i++) steps[4 + i] = (HudPreviewScreen.Shot.Icons, i, $"hud-icons-{i + 1}.png", 4);
        return steps;
    }
}
