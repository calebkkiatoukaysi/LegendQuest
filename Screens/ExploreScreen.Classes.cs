using System;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Combat;
using LegendQuest.Rules;
using LegendQuest.StateManagement;

namespace LegendQuest.Screens;

/// <summary>
/// Class handling on the zone screen (10-classes.md §1.2 and §4): K opens the Classes page, a trainer's
/// screen opens after their conversation, and a class trial is fought right after it's bought.
/// </summary>
/// <remarks>
/// A training conversation only names the trainer (DialogueEffect.Train); the screen opens when the
/// conversation ends, like a shop. In a trial the character learning the class becomes the one you
/// control and fights alone (EncounterDefinition.Alone).
/// </remarks>
public partial class ExploreScreen
{
    private readonly InputAction _openClasses = new(Array.Empty<Buttons>(), new[] { Keys.K }, true);

    /// <summary>Trainer to open when the current conversation ends (set by OnDialogue), or null.</summary>
    private string _trainAfterTalk;

    /// <summary>K opens the Classes page. Returns true if it opened.</summary>
    private bool HandleClassesInput(InputState input)
    {
        if (!_openClasses.Occurred(input)) return false;
        OpenClasses(null);
        return true;
    }

    /// <summary>Opens a trainer's screen, or the Classes page if trainer is null, for the controlled character.</summary>
    private void OpenClasses(TrainerDefinition trainer)
    {
        Halt();
        var screen = new ClassTrainerScreen(_game, trainer, _game.Leader);
        screen.Changed += Redress;
        screen.TrialChosen += (trial, member) =>
        {
            if (member != _game.Leader) SelectLeader(member);
            StartFight(EncounterCatalog.Get(trial));
        };
        ScreenManager.AddScreen(screen);
    }

    /// <summary>Opens the trainer the last conversation asked for, if any.</summary>
    private void OpenAwaitedTrainer()
    {
        if (_trainAfterTalk is not string id) return;
        _trainAfterTalk = null;
        OpenClasses(TrainerCatalog.Get(id));
    }
}
