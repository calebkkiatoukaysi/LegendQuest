using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LegendQuest.World;

/// <summary>
/// One zone file line, split up: the words before the =, and what's after it, split at each ·
/// into the body and fields.
/// </summary>
/// <remarks>
/// A zone file line is head = body · field · field. A field is a single word (mark) or a key plus
/// a value (gold 15, patrol 400 1200); double quotes around a value are removed. The loader takes
/// out each field it knows, then calls Done, which throws if anything is left over, like the old
/// map loader caught typos. A ; outside quotes starts a comment, removed before the line gets here.
/// </remarks>
internal sealed class ZoneLine
{
    /// <summary>Separator between the body and fields: a middle dot.</summary>
    internal const char Separator = '·';

    private readonly string _file;
    private readonly Dictionary<string, string> _fields = new();

    /// <summary>Line number in the file, for errors.</summary>
    public int Line { get; }

    /// <summary>Its first word in lower case: a setting or an object kind.</summary>
    public string Key { get; }

    /// <summary>Every word before the =, Key first.</summary>
    public IReadOnlyList<string> Head { get; }

    /// <summary>Everything after the =, trimmed, or null if there's no =.</summary>
    public string Body { get; }

    /// <summary>Body split at each · outside quotes, each trimmed. Empty if there's no body.</summary>
    public IReadOnlyList<string> Segments { get; }

    /// <summary>Splits a line.</summary>
    /// <param name="file">The file name used in errors: Zones/docks.txt.</param>
    /// <param name="number">The line number.</param>
    /// <param name="text">The line, trimmed, with its comment removed.</param>
    public ZoneLine(string file, int number, string text)
    {
        _file = file;
        Line = number;

        int equals = OutsideQuotes(text, '=');
        string head = equals < 0 ? text : text[..equals];
        string[] words = head.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) throw Fail("a line has to start with a key");

        words[0] = words[0].ToLowerInvariant();
        Head = words;
        Key = words[0];
        Body = equals < 0 ? null : text[(equals + 1)..].Trim();
        Segments = Body is null ? Array.Empty<string>() : Split(Body);
    }

    /// <summary>Reads Segments from this index on as key-value fields for the getters below.</summary>
    /// <param name="first">The first segment that's a field (earlier ones are the body).</param>
    public void TakeFields(int first)
    {
        for (int i = first; i < Segments.Count; i++)
        {
            string field = Segments[i];
            if (field.Length == 0) throw Fail($"there's an empty field (two {Separator}s together, or one at the end)");
            if (field[0] == '"') throw Fail($"{field} is a quoted value with no key in front of it");

            int space = field.IndexOfAny(new[] { ' ', '\t' });
            string key = (space < 0 ? field : field[..space]).ToLowerInvariant();
            string value = space < 0 ? null : field[(space + 1)..].Trim();
            if (value is not null && value.StartsWith('"')) value = Unquote(value, key);
            if (!_fields.TryAdd(key, value)) throw Fail($"{key} is set twice");
        }
    }

    /// <summary>Takes out a field's value, or null if the line doesn't have it.</summary>
    /// <param name="key">The field.</param>
    public string Text(string key)
    {
        if (!_fields.Remove(key, out string value)) return null;
        return value ?? throw Fail($"{key} needs a value");
    }

    /// <summary>Takes out a required field.</summary>
    /// <param name="key">The field.</param>
    /// <param name="kind">What the line is, for the error.</param>
    public string Required(string key, string kind) => Text(key) ?? throw Fail($"a {kind} has to set {key}");

    /// <summary>Takes out a single-word field like mark, and returns whether it was there.</summary>
    /// <param name="key">The field.</param>
    public bool Flag(string key)
    {
        if (!_fields.Remove(key, out string value)) return false;
        return value is null ? true : throw Fail($"{key} is a word on its own, with nothing after it");
    }

    /// <summary>Takes out a yes or no, or the fallback if not set.</summary>
    /// <param name="key">The field.</param>
    /// <param name="fallback">Value when the line doesn't set it.</param>
    public bool YesNo(string key, bool fallback) => Text(key) is string text ? ReadYesNo(text, key) : fallback;

    /// <summary>Takes out a number 0 or higher, or the fallback if not set.</summary>
    /// <param name="key">The field.</param>
    /// <param name="fallback">Value when the line doesn't set it.</param>
    public float Number(string key, float fallback)
    {
        string text = Text(key);
        if (text is null) return fallback;
        float value = ReadNumber(text, key);
        return value >= 0f ? value : throw Fail($"{key} can't be less than 0");
    }

    /// <summary>Takes out a multi-number field like patrol 400 1200, or null if not set.</summary>
    /// <param name="key">The field.</param>
    /// <param name="count">How many numbers it must have.</param>
    public float[] Numbers(string key, int count) => Text(key) is string text ? ReadNumbers(text, key, count) : null;

    /// <summary>Takes out when and unless, which most objects can have.</summary>
    public MapPresence Presence() => new(Text("when"), Text("unless"));

    /// <summary>Checks every field on the line was used.</summary>
    /// <param name="kind">What the line is.</param>
    /// <param name="allowed">The fields its kind allows, for the error.</param>
    /// <exception cref="InvalidOperationException">If one wasn't, meaning it's misspelled or on the wrong kind.</exception>
    public void Done(string kind, string allowed)
    {
        if (_fields.Count == 0) return;
        throw Fail($"a {kind} has no field called {string.Join(", ", _fields.Keys)} (it has {allowed})");
    }

    /// <summary>Reads a yes or no.</summary>
    /// <param name="text">The file's text.</param>
    /// <param name="what">What it is, for the error.</param>
    public bool ReadYesNo(string text, string what) => text.ToLowerInvariant() switch
    {
        "yes" or "true" => true,
        "no" or "false" => false,
        _ => throw Fail($"{what} has to be yes or no, not {text}"),
    };

    /// <summary>Reads a number. Anything except infinity or NaN.</summary>
    /// <param name="text">The file's text.</param>
    /// <param name="what">What it is, for the error.</param>
    public float ReadNumber(string text, string what)
    {
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) || !float.IsFinite(value))
            throw Fail($"{what} has to be a number, not {text}");
        return value;
    }

    /// <summary>Reads several space-separated numbers.</summary>
    /// <param name="text">The file's text.</param>
    /// <param name="what">What they are, for the error.</param>
    /// <param name="count">How many there must be.</param>
    public float[] ReadNumbers(string text, string what, int count)
    {
        string[] parts = text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != count) throw Fail($"{what} has to be {count} numbers, not {text}");

        var numbers = new float[count];
        for (int i = 0; i < count; i++) numbers[i] = ReadNumber(parts[i], what);
        return numbers;
    }

    /// <summary>Reads an integer at or above a minimum.</summary>
    /// <param name="text">The file's text.</param>
    /// <param name="what">What it is, for the error.</param>
    /// <param name="least">The minimum.</param>
    public int ReadWhole(string text, string what, int least = 0)
    {
        if (!int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value))
            throw Fail($"{what} has to be a whole number, not {text}");
        return value >= least ? value : throw Fail($"{what} has to be {least} or more, not {text}");
    }

    /// <summary>Checks something is a single word: an id, a name, a prop.</summary>
    /// <param name="text">The file's text.</param>
    /// <param name="what">What it is, for the error.</param>
    public string ReadWord(string text, string what)
    {
        if (string.IsNullOrEmpty(text) || text.Contains('"')) throw Fail($"{what} has to be one word, not {text}");
        foreach (char c in text)
            if (char.IsWhiteSpace(c)) throw Fail($"{what} has to be one word, not {text}");
        return text;
    }

    /// <summary>Removes the double quotes from a value that must have them, like a door's name.</summary>
    /// <param name="text">The file's text.</param>
    /// <param name="what">What it is, for the error.</param>
    public string Unquote(string text, string what)
    {
        if (text.Length < 3 || text[0] != '"' || text[^1] != '"' || text[1..^1].Contains('"'))
            throw Fail($"{what} has to be in double quotes, like \"The Rusty Anvil\", with no \" inside, not {text}");
        return text[1..^1];
    }

    /// <summary>An error about this line.</summary>
    /// <param name="message">What's wrong.</param>
    public InvalidOperationException Fail(string message) => ZoneLoader.Fail(_file, Line, message);

    /// <summary>Index of the first occurrence of a character outside double quotes, or -1.</summary>
    /// <param name="text">The text to search.</param>
    /// <param name="c">The character.</param>
    internal static int OutsideQuotes(string text, char c)
    {
        bool quoted = false;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '"') quoted = !quoted;
            else if (text[i] == c && !quoted) return i;
        }
        return -1;
    }

    /// <summary>Splits a line's body at each separator outside quotes, trimming each piece.</summary>
    private List<string> Split(string body)
    {
        var parts = new List<string>();
        var part = new StringBuilder();
        bool quoted = false;
        foreach (char c in body)
        {
            if (c == '"') quoted = !quoted;
            if (c == Separator && !quoted)
            {
                parts.Add(part.ToString().Trim());
                part.Clear();
            }
            else part.Append(c);
        }
        if (quoted) throw Fail("a \" is never closed");
        parts.Add(part.ToString().Trim());
        return parts;
    }
}
