using System;

namespace LegendQuest.Dialogue;

/// <summary>
/// Self-tests for the script checks (--simulate selftest): a line that can never be said fails
/// validation, and lines the runner can still reach pass.
/// </summary>
public static class DialogueSelfTests
{
    /// <summary>Validates small made-up scripts and prints a line for each one that comes out wrong.</summary>
    /// <returns>True if every script passed or failed as it should.</returns>
    public static bool ReachableLines()
    {
        bool passed = true;

        void Expect(string name, bool unreachable, params DialogueNode[] nodes)
        {
            var script = new DialogueScript { Id = "selftest-" + name, Nodes = nodes };
            bool threw = false;
            try
            {
                script.Validate();
            }
            catch (InvalidOperationException e) when (e.Message.Contains("can never be said", StringComparison.Ordinal))
            {
                threw = true;
            }
            if (threw == unreachable) return;
            passed = false;
            Console.WriteLine($"  dialogue {name}: expected {(unreachable ? "a line that can never be said" : "every line reachable")}");
        }

        // The Mirewood mistake: the first voice's line jumps away, so the other voice's line under it is never said.
        Expect("skipped-voice", true,
            new DialogueNode { Speaker = "you", Line = "Honest.", Conditions = new[] { DialogueCondition.Is("honest") }, Next = "after" },
            new DialogueNode { Speaker = "you", Line = "Witty.", Conditions = new[] { DialogueCondition.Is("witty") } },
            new DialogueNode { Id = "after", Speaker = "you", Line = "Then on." });

        // The fix: each voice's line goes on to the next one, so a failed condition falls through.
        Expect("voices-in-a-row", false,
            new DialogueNode { Speaker = "you", Line = "Honest.", Conditions = new[] { DialogueCondition.Is("honest") } },
            new DialogueNode { Speaker = "you", Line = "Witty.", Conditions = new[] { DialogueCondition.Is("witty") } },
            new DialogueNode { Speaker = "you", Line = "Then on." });

        // A question: one answer ends it, the other goes on to the line under it.
        Expect("question", false,
            new DialogueNode
            {
                Speaker = "you", Line = "Well?",
                Options = new[] { new DialogueOption { Text = "Go on." }, new DialogueOption { Text = "Stop.", Next = DialogueScript.End } },
            },
            new DialogueNode { Speaker = "you", Line = "Going on." });

        // A question whose options can all be hidden: with none showing it goes on to the line under it.
        Expect("all-options-hidden", false,
            new DialogueNode
            {
                Speaker = "you", Line = "Well?",
                Options = new[]
                {
                    new DialogueOption { Text = "Honest.", Conditions = new[] { DialogueCondition.Is("honest") }, Next = "after" },
                    new DialogueOption { Text = "Witty.", Conditions = new[] { DialogueCondition.Is("witty") }, Next = "after" },
                },
            },
            new DialogueNode { Speaker = "you", Line = "Nothing to say.", Next = DialogueScript.End },
            new DialogueNode { Id = "after", Speaker = "you", Line = "Then on." });

        // Same, but a locked option always shows greyed out, so the line under it is never said.
        Expect("locked-option-shows", true,
            new DialogueNode
            {
                Speaker = "you", Line = "Well?",
                Options = new[]
                {
                    new DialogueOption { Text = "Honest.", Conditions = new[] { DialogueCondition.Is("honest") }, Next = "after" },
                    new DialogueOption { Text = "Witty.", Conditions = new[] { DialogueCondition.Is("witty") }, Locked = true, Next = "after" },
                },
            },
            new DialogueNode { Speaker = "you", Line = "Nothing to say.", Next = DialogueScript.End },
            new DialogueNode { Id = "after", Speaker = "you", Line = "Then on." });

        return passed;
    }
}
