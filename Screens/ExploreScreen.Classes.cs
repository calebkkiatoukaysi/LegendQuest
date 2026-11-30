using System;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Combat;
using LegendQuest.Rules;
using LegendQuest.StateManagement;

namespace LegendQuest.Screens;

/// <summary>
/// The zone screen's part of classes (10-classes.md §1.2 and §4): K for the party's Classes page, a
/// trainer's screen once the talking's done, and a trial fought straight after it's bought.
/// </summary>
/// <remarks>
/// A conversation that trains only says which trainer (DialogueEffect.Train), and the screen opens when
/// it's over, as a shop does. A trial makes whoever's learning the class the one you control, so they
/// fight it alone where they stand (EncounterDefinition.Alone).
/// </remarks>
public partial class ExploreScreen
{
    private readonly InputAction _openClasses = new(Array.Empty<Buttons>(), new[] { Keys.K }, true);

    /// <summary>The trainer the conversation that's up has asked for when it's over (OnDialogue notes it), or null.</summary>
    private string _trainAfterTalk;

    /// <summary>K for the Classes page.</summary>
    /// <returns>True if it opened.</returns>
    private bool HandleClassesInput(InputState input)
    {
        if (!_openClasses.Occurred(input)) return false;
        OpenClasses(null);
        return true;
    }

    /// <summary>Opens the trainer screen for a trainer, or the Classes page for null, on whoever you're controlling.</summary>
    /// <param name="trainer">The trainer, or null.</param>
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

    /// <summary>Opens the trainer the conversation that's just ended asked for, if it asked for one.</summary>
    private void OpenAwaitedTrainer()
    {
        if (_trainAfterTalk is not string id) return;
        _trainAfterTalk = null;
        OpenClasses(TrainerCatalog.Get(id));
    }
}
