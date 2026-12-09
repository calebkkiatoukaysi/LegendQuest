using System.Globalization;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;
using LegendQuest.Components;

namespace LegendQuest.Screens;

/// <summary>
/// The hover card for a fighter in the room during a fight: name, health, armor, what they're
/// charging, their target, and what clicking them does.
/// </summary>
/// <remarks>
/// The HUD places its own card for slots and auras (CombatHud.PlaceCard). This one is for fighters
/// under the mouse. The last line, in torchlight color, says what a click does. The fight's Draw
/// places it once a frame and then draws its plate and words over everything else.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Fills and places the hover card for the fighter under the mouse, or hides it if there's none.</summary>
    private void PlaceFighterCard()
    {
        if (_hoverFighter is not Fighter fighter || _proofAutoplay && _proofAim is null)
        {
            _card.Hide();
            return;
        }
        Fighter leader = _battle.Leader;

        _card.Clear();
        _card.Line(fighter.Name.ToUpperInvariant(), fighter.Side == Side.Foes ? CombatStyle.FoeLine : Palette.Gold);
        _card.Line(LineOf(fighter), Palette.Note);
        _card.Line(string.Format(CultureInfo.InvariantCulture, "{0} / {1} HP  ·  AC {2}", fighter.Hp, fighter.MaxHp, fighter.BaseAc), Palette.Bone);
        if (fighter.TempHp > 0) _card.Line($"+{fighter.TempHp} SHIELD", Palette.Bone);

        if (fighter.Casting is CastView cast)
            _card.Line((cast.Telegraph ? "WINDING UP " : "CASTING ") + cast.Name.ToUpperInvariant(), CombatStyle.Threat);
        if (fighter.IsDown) _card.Line($"DOWN  ·  SAVES {fighter.DeathSuccesses} MADE, {fighter.DeathFailures} FAILED", Palette.Ember);
        if (fighter.Side == Side.Foes && fighter.Target is Fighter after) _card.Line("AFTER " + (after == leader ? "YOU" : after.Name.ToUpperInvariant()), Palette.Note);
        if (fighter.Auras.Count > 0) _card.Line(fighter.Auras.Count == 1 ? "1 AURA ON THEM" : $"{fighter.Auras.Count} AURAS ON THEM", Palette.Note);

        if (leader is not null && fighter != leader)
        {
            _card.Gap();
            string does = fighter.Side == Side.Foes ? "CLICK  ·  TARGET AND ATTACK"
                : fighter.IsDown ? "CLICK  ·  TARGET, AND HELP THEM UP"
                : "CLICK  ·  TARGET, FOR HEALS AND HELP";
            _card.Line(does, Palette.Torch);
        }
        _card.PlaceByMouse(_mouse);
    }
}
