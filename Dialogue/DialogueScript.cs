using System;
using System.Collections.Generic;
using System.Linq;
using LegendQuest.Story;

namespace LegendQuest.Dialogue;

/// <summary>
/// One conversation: who it's with, when it can happen, and all its lines.
/// </summary>
/// <remarks>
/// Data only. DialogueRunner plays it against a game. Talking to someone on a map picks their first
/// script whose Needs are all set and whose Unless flags aren't. Scene ids match the story's,
/// lowercased (A1-C1-01 is a1-c1-01), so a line can be traced back to the script.
/// </remarks>
public sealed class DialogueScript
{
    /// <summary>The target that ends the conversation.</summary>
    public const string End = "end";

    /// <summary>Max options per question. The panel has room for four.</summary>
    private const int MostOptions = 4;

    /// <summary>Min options per question. One isn't a question.</summary>
    private const int FewestOptions = 2;

    /// <summary>Highest allowed DC. Anything over 30 is impossible in 5e.</summary>
    private const int HighestDc = 30;

    /// <summary>Its id. Triggers, scenes and other scripts start it by this.</summary>
    public required string Id { get; init; }

    /// <summary>The map character it's with, or null if only a trigger, scene or another script starts it.</summary>
    public string With { get; init; }

    /// <summary>Flags that must be set for talking to them to start it.</summary>
    public IReadOnlyList<string> Needs { get; init; } = new string[0];

    /// <summary>Flags that stop it from starting. A script that sets one of these only plays once.</summary>
    public IReadOnlyList<string> Unless { get; init; } = new string[0];

    /// <summary>The marker over the character while this would start: a gold "!" for work or a quest, a red one for an event, or none.</summary>
    public MarkerKind Marker { get; init; }

    /// <summary>The zone it happens in (ZoneCatalog id), or null if it's not in a zone (like the creation screen's).</summary>
    /// <remarks>Only used by the startup check, which looks for the spawns and people its cues name. At runtime the cues play on whatever map it's played over.</remarks>
    public string Map { get; init; }

    /// <summary>Every line, in order. It starts on the first.</summary>
    public required IReadOnlyList<DialogueNode> Nodes { get; init; }

    /// <summary>Stage cues after the last line, in order (the cue lines below it in the script). They play once the last line closes, before the conversation ends.</summary>
    public IReadOnlyList<StageCue> Closing { get; init; } = new StageCue[0];

    /// <summary>Each node's index in Nodes by id. Built by Validate.</summary>
    private Dictionary<string, int> _index;

    /// <summary>Whether it can start with these flags set.</summary>
    public bool CanStart(ISet<string> flags)
    {
        foreach (string flag in Needs)
            if (!flags.Contains(flag)) return false;
        foreach (string flag in Unless)
            if (flags.Contains(flag)) return false;
        return true;
    }

    /// <summary>A node's index in Nodes.</summary>
    /// <param name="id">The node's id.</param>
    /// <returns>Its index, or -1 for End.</returns>
    public int IndexOf(string id) => id == End ? -1 : _index[id];

    /// <summary>Checks the script can be played as written, and builds the index.</summary>
    /// <remarks>
    /// Throws on purpose, like The Black Box's. Each fault is a typo that would otherwise only show up
    /// mid-conversation: a Next pointing nowhere, a question with one option, a check with nowhere to
    /// go, an effect with an unknown meter, an unknown expression, a cue with an unknown verb.
    /// </remarks>
    /// <exception cref="InvalidOperationException">If it can't be played as written.</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id)) throw new InvalidOperationException("A script has no id.");
        if (Nodes.Count == 0) throw Fail("has no lines");

        var index = new Dictionary<string, int>();
        for (int i = 0; i < Nodes.Count; i++)
        {
            string id = Nodes[i].Id;
            if (id is null) continue;
            if (id == End) throw Fail($"line {i} is called {End}, which means the end");
            if (!index.TryAdd(id, i)) throw Fail($"has two lines called {id}");
        }
        _index = index;

        for (int i = 0; i < Nodes.Count; i++)
        {
            DialogueNode node = Nodes[i];
            string where = node.Id ?? "line " + i;
            if (string.IsNullOrWhiteSpace(node.Speaker)) throw Fail($"{where} has nobody saying it");
            if (string.IsNullOrWhiteSpace(node.Line)) throw Fail($"{where} says nothing");
            CheckTarget(where, "Next", node.Next);
            CheckAll(where, node.Conditions, node.Effects);
            CheckCues(where, node.Cues);
            if (node.Painting is not null && !Paintings.Exists(node.Painting)) throw Fail($"{where} shows a painting, {node.Painting}, that doesn't exist");
            if (node.Expression is not null && !Expressions.Exists(node.Expression)) throw Fail($"{where} is said with a face, {node.Expression}, that isn't one of the thirteen");

            if (node.Options.Count > 0 && (node.Options.Count < FewestOptions || node.Options.Count > MostOptions))
                throw Fail($"{where} has {node.Options.Count} options; a question has {FewestOptions} to {MostOptions}");
            if (node.Options.Count > 0 && node.Next is not null) throw Fail($"{where} has options and a Next; the options say where it goes");
            if (node.Seconds > 0f && (node.Options.Count == 0 || node.Timeout is null)) throw Fail($"{where} is on a clock but has no options or nowhere to go when it runs out");
            if (node.Seconds > 0f) CheckTarget(where, "Timeout", node.Timeout);

            for (int o = 0; o < node.Options.Count; o++)
            {
                DialogueOption option = node.Options[o];
                string what = $"{where}, option {o + 1}";
                if (string.IsNullOrWhiteSpace(option.Text)) throw Fail($"{what} says nothing");
                CheckAll(what, option.Conditions, option.Effects);
                if (option.Check is null)
                {
                    CheckTarget(what, "Next", option.Next);
                    continue;
                }

                if (option.OnSuccess is null || option.OnFailure is null) throw Fail($"{what} rolls a check without somewhere to go on a pass and a fail");
                if (option.Check.Dc < 1 || option.Check.Dc > HighestDc) throw Fail($"{what} has a DC of {option.Check.Dc}");
                if (!Enum.IsDefined(option.Check.Ability)) throw Fail($"{what} checks an ability that doesn't exist");
                CheckTarget(what, "OnSuccess", option.OnSuccess);
                CheckTarget(what, "OnFailure", option.OnFailure);
                foreach (DialogueCondition condition in option.Check.Advantage)
                    if (condition.Problem() is string problem) throw Fail($"{what}'s advantage {problem}");
            }
        }

        CheckCues("the closing", Closing);
        CheckReachable();
    }

    /// <summary>
    /// Throws if a line can never be said. A line whose conditions fail goes to its own Next, not the
    /// line under it, so a line written as the other choice under a line that jumps away is skipped too.
    /// </summary>
    private void CheckReachable()
    {
        var reached = new bool[Nodes.Count];
        var waiting = new Stack<int>();
        waiting.Push(0);
        while (waiting.Count > 0)
        {
            int i = waiting.Pop();
            if (i < 0 || reached[i]) continue;
            reached[i] = true;

            DialogueNode node = Nodes[i];
            // A plain line goes on to its Next (All is true with no options). A question goes on from its
            // answers, or to the line under it when its conditions fail or none of its options show. An
            // option only hides if it has conditions and isn't locked.
            bool allCanHide = node.Options.All(option => option.Conditions.Count > 0 && !option.Locked);
            if (node.Conditions.Count > 0 || allCanHide) waiting.Push(After(i, node.Next));
            if (node.Seconds > 0f) waiting.Push(After(i, node.Timeout));
            foreach (DialogueOption option in node.Options)
            {
                if (option.Check is null)
                {
                    waiting.Push(After(i, option.Next));
                    continue;
                }
                waiting.Push(After(i, option.OnSuccess));
                waiting.Push(After(i, option.OnFailure));
            }
        }

        for (int i = 0; i < Nodes.Count; i++)
            if (!reached[i])
                throw Fail($"{Nodes[i].Id ?? "line " + i} can never be said. A line whose conditions fail goes to its own Next, not the line under it");
    }

    /// <summary>Where a target leads from a line, the way the runner follows it: null is the next line, End is -1.</summary>
    private int After(int from, string target) => target is not null ? IndexOf(target) : from + 1 < Nodes.Count ? from + 1 : -1;

    /// <summary>Throws if a target points to a line that doesn't exist. Null and End are fine.</summary>
    private void CheckTarget(string where, string what, string target)
    {
        if (target is not null && target != End && !_index.ContainsKey(target))
            throw Fail($"{where} has a {what} of {target}, and there's no line called that");
    }

    /// <summary>Throws if any condition or effect is malformed.</summary>
    private void CheckAll(string where, IReadOnlyList<DialogueCondition> conditions, IReadOnlyList<DialogueEffect> effects)
    {
        foreach (DialogueCondition condition in conditions)
            if (condition.Problem() is string problem) throw Fail($"{where} has a condition that {problem}");
        foreach (DialogueEffect effect in effects)
            if (effect.Problem() is string problem) throw Fail($"{where} has an effect that {problem}");
    }

    /// <summary>Throws if any cue is malformed.</summary>
    private void CheckCues(string where, IReadOnlyList<StageCue> cues)
    {
        foreach (StageCue cue in cues)
            if (cue.Problem() is string problem) throw Fail($"{where} has a cue that {problem}");
    }

    /// <summary>The exception for a fault, prefixed with the script's id.</summary>
    private InvalidOperationException Fail(string message) => new($"Dialogue {Id}: {message}.");
}
