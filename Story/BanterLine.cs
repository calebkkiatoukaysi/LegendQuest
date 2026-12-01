namespace LegendQuest.Story;

/// <summary>One line of a banter, shown in a bubble over the speaker's head.</summary>
/// <param name="Speaker">You, the Soul-Bound, a companion's origin id, or a map character's id (tomas, gossip-a).</param>
/// <param name="Line">The text. Can use {name}, {sb} and the other dialogue tokens.</param>
public readonly record struct BanterLine(string Speaker, string Line);
