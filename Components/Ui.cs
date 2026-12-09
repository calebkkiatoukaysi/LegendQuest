using System;

namespace LegendQuest.Components;

/// <summary>
/// The sizes every menu, form and popup is laid out from: one spacing scale, four panel widths,
/// two veil strengths and two fade times. Screens use these instead of their own numbers so they
/// all line up the same way.
/// </summary>
public static class Ui
{
    /// <summary>The spacing scale, in screen pixels. Every gap and inset is one of these.</summary>
    /// <remarks>Hair is between two lines of one thing, Tight between rows of a list, Small between a control and its note, Gap between buttons, Section between parts of a form.</remarks>
    public const int Hair = 4;
    public const int Tight = 8;
    public const int Small = 12;
    public const int Gap = 16;
    public const int Section = 24;

    /// <summary>Padding inside a panel, and the margin between a full-screen panel and the canvas edge.</summary>
    public const int Padding = 40;
    public const int Margin = 24;

    /// <summary>Inset of text from the edge of a row or plate.</summary>
    public const int RowInset = 16;

    /// <summary>Panel widths: a column of buttons, a form with rows, a two-page book, and the whole canvas inside its margins.</summary>
    public const int NarrowWidth = 720;
    public const int FormWidth = 960;
    public const int WideWidth = 1260;
    public const int FullWidth = 1520;

    /// <summary>Height of a full-screen panel, and its top on the canvas.</summary>
    public const int FullHeight = LegendQuestGame.ScreenHeight - Margin * 2;
    public const int FullTop = Margin;

    /// <summary>Height of a row with a value on it (options, character creation), and of a tab.</summary>
    public const int RowHeight = 48;

    /// <summary>Veil strengths: the light one keeps the room in view behind a small popup or a conversation, the full one hides it behind a screen-sized panel.</summary>
    public const float Veil = 0.35f;
    public const float FullVeil = 0.86f;

    /// <summary>Fade times: popups, and whole scenes like the title.</summary>
    public static readonly TimeSpan Quick = TimeSpan.FromSeconds(0.2);
    public static readonly TimeSpan Slow = TimeSpan.FromSeconds(0.5);

    /// <summary>How far a popup rises into place as it fades in, in screen pixels.</summary>
    public const float Rise = 16f;

    /// <summary>How long a tab or page takes to fade over the last one, in seconds.</summary>
    public const float SwitchSeconds = 0.15f;

    /// <summary>Thickness of the gold marker beside a picked row and under an open tab.</summary>
    public const int Marker = 4;

    /// <summary>A smooth ease-out: quick at first, slowing into place.</summary>
    /// <param name="t">Progress, 0 to 1.</param>
    public static float EaseOut(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return 1f - (1f - t) * (1f - t) * (1f - t);
    }
}
