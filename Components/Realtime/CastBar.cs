using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// A cast bar: fills up as the cast progresses, with the icon on the left, the spell name inside,
/// and the time left on the right.
/// </summary>
/// <remarks>
/// The leader's bar fills gold, over the hotbar's slots. An enemy's bar is orange when it can be
/// interrupted, and lavender with a small lock when it can't, so you can tell at a glance whether to
/// interrupt. An interrupted cast shows full and red with INTERRUPTED for as long as the screen
/// keeps it. A bright line marks the fill's leading edge.
/// </remarks>
public static class CastBar
{
    /// <summary>Fill colors: party, interruptible enemy, uninterruptible enemy, interrupted.</summary>
    public static readonly Color PartyFill = new(240, 196, 90);
    public static readonly Color FoeFill = new(246, 132, 52);
    public static readonly Color LockedFill = Palette.Faded;
    public static readonly Color StoppedFill = new(196, 46, 46);

    /// <summary>Text shown for an interrupted cast.</summary>
    private const string Stopped = "INTERRUPTED";

    /// <summary>Text inset from the bar ends, in screen pixels.</summary>
    private const int TextInset = 6;

    /// <summary>Minimum bar height to fit the icon: native icon size plus an edge.</summary>
    public const int IconRoom = 26;

    /// <summary>Whether the cast's icon is drawn: it has one, and the bar is tall enough.</summary>
    public static bool HasIcon(CastView cast, Rectangle area) => cast.IconId is not null && area.Height >= IconRoom;

    /// <summary>The bar itself, after the square icon area on the left.</summary>
    /// <param name="area">Whole cast bar, icon included.</param>
    /// <param name="icon">Whether there's an icon.</param>
    public static Rectangle Bar(Rectangle area, bool icon) =>
        icon ? new Rectangle(area.X + area.Height + 2, area.Y, area.Width - area.Height - 2, area.Height) : area;

    /// <summary>Draws the bar, fill and icon. Use a point-sampled batch.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="kit">Shared HUD art.</param>
    /// <param name="area">Bar area with icon, in screen pixels. Its height is the icon size.</param>
    /// <param name="cast">The cast.</param>
    /// <param name="foe">Whether it's an enemy's cast.</param>
    /// <param name="alpha">Opacity.</param>
    public static void DrawArt(SpriteBatch spriteBatch, HudKit kit, Rectangle area, CastView cast, bool foe, float alpha)
    {
        if (cast is null) return;
        bool icon = HasIcon(cast, area);
        if (icon)
        {
            var box = new Rectangle(area.X, area.Y, area.Height, area.Height);
            spriteBatch.Draw(kit.Pixel, box, HudKit.BarEdge * alpha);
            var at = new Vector2(box.X + (box.Width - kit.Icons.Size) / 2, box.Y + (box.Height - kit.Icons.Size) / 2);
            kit.Icons.Draw(spriteBatch, cast.IconId, at, 1f, Color.White * alpha, "telegraph");
        }

        Rectangle bar = Bar(area, icon);
        Color fill = cast.Interrupted ? StoppedFill : !foe ? PartyFill : cast.Interruptible ? FoeFill : LockedFill;
        float progress = cast.Interrupted ? 1f : MathHelper.Clamp(cast.Progress, 0f, 1f);
        kit.Bar(spriteBatch, bar, progress, fill, alpha);

        Rectangle inside = HudKit.Inside(bar);
        if (!cast.Interrupted && progress > 0f && progress < 1f)
        {
            int edge = inside.X + (int)MathF.Round(inside.Width * progress);
            spriteBatch.Draw(kit.Pixel, new Rectangle(edge - 1, inside.Y, 2, inside.Height), Color.White * (0.9f * alpha));
        }
        if (foe && !cast.Interruptible && !cast.Interrupted) DrawLock(spriteBatch, kit, new Point(bar.Right + 3, bar.Center.Y), alpha);
    }

    /// <summary>Draws the cast name in the bar and the time left on the right. Use a linear-sampled batch after DrawArt.</summary>
    public static void DrawWords(SpriteBatch spriteBatch, HudKit kit, Rectangle area, CastView cast, float alpha)
    {
        if (cast is null) return;
        Rectangle bar = Bar(area, HasIcon(cast, area));
        float middle = bar.Center.Y;
        string name = cast.Interrupted ? Stopped : cast.Name.ToUpperInvariant();
        HudKit.Outlined(spriteBatch, kit.Small, name, new Vector2(bar.X + TextInset, middle), Color.White * alpha, alpha, middle: true);
        if (!cast.Interrupted && cast.Left > 0f)
            HudKit.Outlined(spriteBatch, kit.Small, HudKit.Seconds(cast.Left), new Vector2(bar.Right - TextInset, middle), Palette.Bone * alpha, alpha, align: 1f, middle: true);
    }

    /// <summary>Draws a small padlock with its left middle at a point, for an uninterruptible cast.</summary>
    private static void DrawLock(SpriteBatch spriteBatch, HudKit kit, Point at, float alpha)
    {
        Color steel = new Color(214, 218, 236) * alpha, dark = HudKit.BarEdge * alpha;
        spriteBatch.Draw(kit.Pixel, new Rectangle(at.X - 1, at.Y - 7, 12, 14), dark);
        spriteBatch.Draw(kit.Pixel, new Rectangle(at.X, at.Y - 1, 10, 7), steel);
        spriteBatch.Draw(kit.Pixel, new Rectangle(at.X + 2, at.Y - 6, 2, 5), steel);
        spriteBatch.Draw(kit.Pixel, new Rectangle(at.X + 6, at.Y - 6, 2, 5), steel);
        spriteBatch.Draw(kit.Pixel, new Rectangle(at.X + 2, at.Y - 6, 6, 2), steel);
        spriteBatch.Draw(kit.Pixel, new Rectangle(at.X + 4, at.Y + 1, 2, 3), dark);
    }
}
