using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Collisions;
using LegendQuest.Components;
using LegendQuest.StateManagement;
using LegendQuest.Tutorial;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// Tutorial tips on the zone screen: detecting when a tip applies, showing its card, and closing it.
/// </summary>
/// <remarks>
/// Each tip shows once per game when it's needed: the first time you can walk, someone's in range, a
/// marker shows, the objective changes, and so on. Most of these are things the screen already tracks
/// every frame, so they're detected here. Player actions (talking, using things, opening the zone map)
/// call TutorialDone from where they happen, which also closes a tip that's been learned. Nothing is
/// detected during conversations or the ship arrival, and the card waits too. The combat partial
/// shows its tips through ShowTutorial too. The proof run silences tips (Tutorials.Quiet) and uses
/// ProofTip to show one for a screenshot.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Seconds of walking before the movement tip counts as learned and closes.</summary>
    private const float MoveTaughtSeconds = 4f;

    /// <summary>Seconds of walking in a zone before the switch-character tip, so it isn't one more thing right on arrival.</summary>
    private const float PartyTipSeconds = 20f;

    /// <summary>How close to a door along the floor you need to be for the door tip, in art pixels.</summary>
    private const float DoorTipReach = 32f;

    /// <summary>Tips seen before the tip about where to find them all.</summary>
    private const int HelpAfterTips = 5;

    /// <summary>The quest board's look in the zone file. It's the only notice board.</summary>
    private const string QuestBoardLook = "notice-board";

    private readonly TutorialPanel _tutorialPanel = new();

    private Tutorials _tutorials;

    /// <summary>Last seen objective and controlled character, to detect changes, and seconds walked in this zone.</summary>
    private string _tutorialObjective;
    private int _tutorialLeader;
    private float _tutorialWalked;

    /// <summary>Whether tips are on, so the screen doesn't repeat what a tip will say.</summary>
    private bool TutorialsOn => _tutorials.On;

    /// <summary>Sets up the tips and their card for this game.</summary>
    private void LoadTutorial()
    {
        _tutorials ??= new Tutorials(_game, _audio.Settings);
        _tutorialPanel.LoadContent(_content, ScreenManager.BlankTexture);
        _tutorialObjective = _game.Objective;
        _tutorialLeader = _game.Leader;
    }

    /// <summary>Queues a tip unless it's been seen or tips are off. Safe to call every frame.</summary>
    /// <param name="tipId">Tip id in TutorialCatalog.</param>
    /// <returns>True if it was queued.</returns>
    private bool ShowTutorial(string tipId) => _tutorials.Show(tipId);

    /// <summary>Marks a tip as learned: closes it if showing and stops it from showing later.</summary>
    private void TutorialDone(string tipId) => _tutorials.Complete(tipId);

    /// <summary>Marks the tip for using this kind of thing as done.</summary>
    private void TutorialUsed(MapInteractable thing) => TutorialDone(TutorialFor(thing));

    /// <summary>Enter, X or a click closes the card. A tip that blocks everything stops you until it's read.</summary>
    /// <param name="input">This frame's input.</param>
    /// <returns>True if the card used the input.</returns>
    private bool HandleTutorialInput(InputState input)
    {
        if (!_tutorialPanel.HandleInput(input, _tutorials)) return false;

        if (_tutorials.Current is { Blocking: true }) Halt();
        return true;
    }

    /// <summary>Whether the mouse is over the card, which sits on top of the room.</summary>
    private bool PointingAtTutorial() => _tutorialPanel.Contains(_mouse);

    /// <summary>Checks tip triggers while you're in control, then slides the card in when there's a tip or out when it's done or something covers the screen.</summary>
    private void UpdateTutorial(GameTime gameTime)
    {
        bool playing = IsActive && !_talking && _arriving == Arriving.None;
        if (playing && !InCombat) NoticeMoments((float)gameTime.ElapsedGameTime.TotalSeconds);
        else _tutorialLeader = _game.Leader;

        _tutorialPanel.Update(gameTime, _tutorials, playing);
    }

    /// <summary>Draws the card over the room: card and key art point-sampled, then the text.</summary>
    /// <param name="spriteBatch">The batch to draw with.</param>
    /// <param name="alpha">Screen fade.</param>
    private void DrawTutorial(SpriteBatch spriteBatch, float alpha)
    {
        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp);
        _tutorialPanel.DrawCard(spriteBatch, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        _tutorialPanel.DrawWords(spriteBatch, alpha);
        spriteBatch.End();
    }

    /// <summary>For the proof run (where tips are silenced): shows a tip next, for a screenshot of its card.</summary>
    internal void ProofTip(string tipId) => _tutorials.ProofShow(tipId);

    /// <summary>Queues a tip for every trigger that holds right now, in a sensible order, and closes tips that have been learned.</summary>
    /// <remarks>Runs every frame you're playing. Show ignores tips already seen, showing or queued, so repeat calls are cheap.</remarks>
    /// <param name="seconds">Frame length.</param>
    private void NoticeMoments(float seconds)
    {
        // Walking: shown as soon as you can move, done after a little walking.
        ShowTutorial(TutorialCatalog.Move);
        if (Leader.IsWalking) _tutorialWalked += seconds;
        if (_tutorialWalked >= MoveTaughtSeconds) TutorialDone(TutorialCatalog.Move);

        // Markers: red over an event, gold over a party member, gold over anyone else.
        foreach ((WalkerSprite walker, _, MarkerKind kind) in _marked)
        {
            if (kind == MarkerKind.Event) ShowTutorial(TutorialCatalog.Event);
            else if (walker is not null && _walkers.Contains(walker)) ShowTutorial(TutorialCatalog.Companion);
            else ShowTutorial(TutorialCatalog.Work);
        }

        // NPCs and things in range, and doors.
        if (_nearNpc is not null) ShowTutorial(TutorialCatalog.Talk);
        if (_nearMember is not null) ShowTutorial(TutorialCatalog.Companion);
        if (_near is MapInteractable thing) ShowTutorial(TutorialFor(thing));
        if (NearDoor()) ShowTutorial(TutorialCatalog.Enter);

        // The objective, the first time it changes.
        if (_game.Objective != _tutorialObjective)
        {
            _tutorialObjective = _game.Objective;
            if (!string.IsNullOrEmpty(_game.Objective)) ShowTutorial(TutorialCatalog.Objective);
        }

        // The zone map, once you're somewhere on the world map.
        if (_zone.World is not null) ShowTutorial(TutorialCatalog.Map);

        // Switching characters: done the first time you switch, shown after walking a while with someone following.
        if (_game.Leader != _tutorialLeader)
        {
            _tutorialLeader = _game.Leader;
            TutorialDone(TutorialCatalog.Party);
        }
        if (_walkers.Count > 1 && _tutorials.Seen(TutorialCatalog.Move) && _tutorialWalked >= PartyTipSeconds) ShowTutorial(TutorialCatalog.Party);

        if (_campers.Count > 0) ShowTutorial(TutorialCatalog.Camp);
        if (_tutorials.SeenCount >= HelpAfterTips) ShowTutorial(TutorialCatalog.Help);
    }

    /// <summary>The tip for using something: a waypoint stone, the quest board, or opening, pulling or reading anything else.</summary>
    private static string TutorialFor(MapInteractable thing)
    {
        if (thing.Kind == InteractableKind.Waypoint) return TutorialCatalog.Waypoint;
        return thing.Look.Id == QuestBoardLook ? TutorialCatalog.Board : TutorialCatalog.Use;
    }

    /// <summary>Whether you're near an open-able door: within DoorTipReach of its base along the floor, near its back edge where doors stand.</summary>
    private bool NearDoor()
    {
        Vector2 feet = Leader.Position;
        foreach (RoomDoor door in Doors())
        {
            if (door.LockedWhy is not null) continue;

            // Horizontal distance from the feet to the doorway; zero if under it.
            float across = MathF.Max(MathF.Max(door.Area.Left - feet.X, feet.X - door.Area.Right), 0f);
            if (across <= DoorTipReach && feet.Y - door.Foot.Y <= DoorTipReach) return true;
        }
        return false;
    }
}
