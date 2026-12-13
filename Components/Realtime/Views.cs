using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;

namespace LegendQuest.Components.Realtime;

// The real-time HUD only draws from these records. The screen builds them each frame from the
// engine state (Combat/Realtime's Battle and Fighters), so the HUD never touches the engine and can
// be drawn from fake data, like the HUD proof stage does. Times are in seconds, fractions are 0 to 1.

/// <summary>Source of a character's face: the same three things CombatArt.Face reads from a FighterView, plus the character sprite sheet they're drawn with.</summary>
/// <param name="Sheet">The sheet the face is cut from, or null.</param>
/// <param name="Shape">The sheet's frame shape.</param>
/// <param name="Art">Imported picture whose portrait is used instead, or null.</param>
/// <param name="Id">Who it is, so someone with a dialogue portrait shows that instead.</param>
/// <param name="People">The character sprite sheet they're drawn with (WalkerSprite.People), whose head is used before Art's, or null.</param>
public sealed record PortraitView(Texture2D Sheet, WalkerShape Shape, ImportedFigure Art, string Id = null, PeopleSheet People = null)
{
    /// <summary>No face: an empty well.</summary>
    public static readonly PortraitView None = new(null, WalkerShape.Person, null);

    /// <summary>The face of someone as they're drawn now, or None for nobody.</summary>
    /// <param name="walker">Their sprite.</param>
    /// <param name="id">Who it is, for a dialogue portrait.</param>
    public static PortraitView Of(WalkerSprite walker, string id = null) =>
        walker is null ? None : new PortraitView(walker.Sheet, walker.Shape, walker.Art, id, walker.People);
}

/// <summary>One aura on a character: a buff, debuff, condition, or damage/healing over time (11-combat.md §4.4).</summary>
/// <param name="IconId">Icon id in Combat/icons.json, an aura's ("burning") or a skill's ("warlock-hex"). Unknown ids fall back to the buff or debuff icon.</param>
/// <param name="Name">Name, for the tooltip.</param>
/// <param name="Stacks">Stack count. 1 or less shows no number.</param>
/// <param name="Remaining">Seconds left, or 0 or less for a permanent one (a passive, a stance).</param>
/// <param name="Total">Full duration in seconds, or 0 for a permanent one.</param>
/// <param name="Beneficial">Whether it's a buff (green edge) or a debuff (red edge).</param>
/// <param name="Text">One-line description for the tooltip, or null.</param>
/// <param name="Source">Who applied it, for the tooltip ("from Sera"), or null.</param>
public sealed record AuraView(string IconId, string Name, int Stacks, float Remaining, float Total, bool Beneficial, string Text = null, string Source = null)
{
    /// <summary>Whether it's permanent, with no timer.</summary>
    public bool Lasting => Total <= 0f || Remaining <= 0f;

    /// <summary>Fraction left: 1 when fresh, or always 1 if permanent.</summary>
    public float Share => Lasting ? 1f : MathHelper.Clamp(Remaining / Total, 0f, 1f);
}

/// <summary>A character's cast bar while they wind something up.</summary>
/// <param name="Name">Spell name as shown on the bar ("OVERHEAD CHOP").</param>
/// <param name="IconId">Icon id, or null.</param>
/// <param name="Progress">Progress, 0 to 1.</param>
/// <param name="Left">Seconds left.</param>
/// <param name="Interruptible">Whether damage, moving or a Stun can stop it. If not, it's grey with a lock.</param>
/// <param name="Interrupted">Whether it was just interrupted. Shows INTERRUPTED in red while the screen keeps it.</param>
public sealed record CastView(string Name, string IconId, float Progress, float Left, bool Interruptible, bool Interrupted = false);

/// <summary>An enemy's telegraph over its head: the attack it's winding up and how full the warning is.</summary>
/// <param name="IconId">Attack icon ("foe-hook-pull"), or null for the plain warning.</param>
/// <param name="Progress">Warning fill, 0 to 1. The attack lands when it's full.</param>
public sealed record TelegraphView(string IconId, float Progress);

/// <summary>
/// A fighter as the frames draw them: player frame, target frame, party row, or the boss frame's
/// fighter.
/// </summary>
/// <param name="Id">Fighter id.</param>
/// <param name="Name">Display name.</param>
/// <param name="Line">Subtitle under the name: "LEVEL 3 SWORDHAND", or an enemy's type.</param>
/// <param name="Portrait">Face source.</param>
/// <param name="Foe">Whether it's an enemy: red health and an enemy frame.</param>
/// <param name="Hp">Current HP.</param>
/// <param name="MaxHp">Max HP.</param>
/// <param name="TempHp">Temp HP, drawn as a pale shield at the end of the bar, or 0.</param>
/// <param name="Focus">Current Focus.</param>
/// <param name="MaxFocus">Max Focus, 100 for everyone. 0 hides the bar (creatures).</param>
/// <param name="ArmourClass">AC, shown on the target frame. 0 hides it.</param>
/// <param name="Auras">Active auras.</param>
/// <param name="Casting">Current cast, or null.</param>
/// <param name="Swing">Auto attack swing progress, 0 to 1, or less than 0 if not swinging.</param>
/// <param name="IsDown">Whether they're Downed (on the ground, rolling death saves).</param>
/// <param name="DeathSuccesses">Death save successes while Downed, 0 to 3.</param>
/// <param name="DeathFailures">Death save failures while Downed, 0 to 3.</param>
/// <param name="IsTarget">Whether they're the leader's target.</param>
/// <param name="IsOut">Whether they're out for the rest of the fight (or dead, for an enemy).</param>
public sealed record FighterHudView(string Id, string Name, string Line, PortraitView Portrait, bool Foe,
    int Hp, int MaxHp, int TempHp, int Focus, int MaxFocus, int ArmourClass,
    IReadOnlyList<AuraView> Auras, CastView Casting, float Swing,
    bool IsDown, int DeathSuccesses, int DeathFailures, bool IsTarget, bool IsOut = false)
{
    /// <summary>Health as a fraction of max HP.</summary>
    public float HealthShare => MaxHp > 0 ? MathHelper.Clamp((float)Hp / MaxHp, 0f, 1f) : 0f;
}

/// <summary>
/// One hotbar slot, keys 1 to 6 (auto attack, three skills, ultimate, potion). The Soul-Link sigil
/// on 7 uses SoulLinkView instead.
/// </summary>
/// <param name="IconId">Icon id in Combat/icons.json, or null if the skill isn't unlocked yet.</param>
/// <param name="Key">Key label in the top corner ("1").</param>
/// <param name="Name">Name, for the tooltip.</param>
/// <param name="FocusCost">Focus cost, shown in blue in the bottom corner. 0 shows nothing.</param>
/// <param name="CooldownLeft">Seconds until ready, or 0.</param>
/// <param name="CooldownTotal">Full cooldown in seconds, for the sweep.</param>
/// <param name="GcdLeft">Global cooldown seconds left, or 0 (always 0 for slots not on the GCD).</param>
/// <param name="GcdTotal">Full global cooldown in seconds.</param>
/// <param name="Usable">Whether pressing it now would do anything. If not, it's dimmed and the tooltip says why.</param>
/// <param name="WhyNot">Why it can't be used, for the tooltip ("Not enough Focus", "Out of reach"), or null.</param>
/// <param name="Affordable">Whether there's enough Focus. If not, it's greyed with the cost in red.</param>
/// <param name="InRange">Whether the target is in range. If not, it's tinted red.</param>
/// <param name="Pressed">Press flash, 1 when pressed, fading to 0. Same as the hotbar's own Press.</param>
/// <param name="Armed">Seconds left on an armed reaction (glows gold while waiting), or 0.</param>
/// <param name="Count">Uses left ("3" potions), shown in gold in the bottom corner, or null.</param>
/// <param name="Detail">Tooltip stats line ("25 FOCUS · 12 s COOLDOWN · MELEE"), or null.</param>
/// <param name="Text">Tooltip description, or null.</param>
/// <param name="Locked">What unlocks an empty slot ("RANK 3"), or null.</param>
public sealed record SlotView(string IconId, string Key, string Name, int FocusCost,
    float CooldownLeft, float CooldownTotal, float GcdLeft, float GcdTotal,
    bool Usable, string WhyNot, bool Affordable, bool InRange, float Pressed, float Armed,
    string Count = null, string Detail = null, string Text = null, string Locked = null)
{
    /// <summary>Whether its own cooldown is running.</summary>
    public bool Cooling => CooldownLeft > 0f && CooldownTotal > 0f;

    /// <summary>Whether the global cooldown sweep shows: it's running and lasts longer than the slot's own cooldown.</summary>
    public bool Global => GcdLeft > 0f && GcdTotal > 0f && GcdLeft > CooldownLeft;
}

/// <summary>The Soul-Link sigil on slot 7 (11-combat.md §5.3).</summary>
/// <param name="Charge">Current charges, 0 to Full.</param>
/// <param name="Full">Charges needed to light it (2).</param>
/// <param name="Broken">Whether the bond is broken or the pair aren't both in the fight: grey and unusable.</param>
/// <param name="Strained">Whether one of the pair is down: violet.</param>
/// <param name="Pressed">Press flash, 0 to 1.</param>
/// <param name="Key">Key label, "7".</param>
/// <param name="Text">Tooltip description, or null.</param>
public sealed record SoulLinkView(int Charge, int Full, bool Broken, bool Strained, float Pressed, string Key = "7", string Text = null)
{
    /// <summary>Whether it's lit and can be used.</summary>
    public bool Ready => !Broken && !Strained && Charge >= Full;
}

/// <summary>A boss for the wide boss frame: the fighter and its phase progress.</summary>
/// <param name="Fighter">The boss fighter.</param>
/// <param name="Title">Smaller title after its name ("Mother of the Quarry"), or null.</param>
/// <param name="Phase">Current phase, from 1.</param>
/// <param name="Thresholds">Health fractions where each later phase starts, highest first (0.66, 0.33). Each gets a tick on the bar and a pip.</param>
/// <param name="PhaseName">Phase name shown before the pips ("ENRAGED"), or null.</param>
public sealed record BossView(FighterHudView Fighter, string Title, int Phase, IReadOnlyList<float> Thresholds, string PhaseName = null)
{
    /// <summary>Number of phases.</summary>
    public int Phases => (Thresholds?.Count ?? 0) + 1;
}

/// <summary>A nameplate over a character's head, in screen space.</summary>
/// <param name="Id">Character id.</param>
/// <param name="Name">Display name.</param>
/// <param name="Head">Top of the head, in screen pixels. The plate sits above it.</param>
/// <param name="Feet">Feet position on screen, for the target ring.</param>
/// <param name="Width">Width on screen, for the target ring.</param>
/// <param name="HealthShare">Health, 0 to 1.</param>
/// <param name="Foe">Whether it's an enemy: red bar and soft red name.</param>
/// <param name="IsTarget">Whether it's the leader's target: brighter, bracketed, with the marker over it.</param>
/// <param name="Telegraph">Current telegraph, or null.</param>
/// <param name="IsDown">Whether they're Downed: the bar goes grey and says DOWN.</param>
/// <param name="Numbers">HP text shown while Alt is held ("22 / 30"), or null.</param>
/// <param name="Hostile">Whether an enemy not yet in a fight can be clicked to start one: the name is a brighter red.</param>
public sealed record NameplateView(string Id, string Name, Vector2 Head, Vector2 Feet, float Width, float HealthShare, bool Foe,
    bool IsTarget, TelegraphView Telegraph, bool IsDown = false, string Numbers = null, bool Hostile = false);

/// <summary>Everything the real-time HUD shows in one frame, for CombatHud to draw.</summary>
/// <param name="Player">The player: their frame, plus cast and swing above the hotbar.</param>
/// <param name="Party">The other party members, one row each under the player frame, in order.</param>
/// <param name="Target">Target frame, or null. Sits under the boss frame when there's a boss.</param>
/// <param name="Boss">Boss frame, or null.</param>
/// <param name="Slots">The six hotbar slots, keys 1 to 6.</param>
/// <param name="Sigil">Soul-Link sigil on 7, or null to leave the slot empty.</param>
/// <param name="Plates">All nameplates, back to front. The one with IsTarget gets the ring and marker.</param>
public sealed record HudView(FighterHudView Player, IReadOnlyList<FighterHudView> Party, FighterHudView Target, BossView Boss,
    IReadOnlyList<SlotView> Slots, SoulLinkView Sigil, IReadOnlyList<NameplateView> Plates);
