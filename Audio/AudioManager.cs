using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Media;
using LegendQuest.Save;

namespace LegendQuest.Audio;

/// <summary>
/// Every song and sound effect in the game, and the volume settings.
/// </summary>
/// <remarks>
/// Uses the same calls as the audio tutorial (loading Songs and SoundEffects, MediaPlayer with
/// IsRepeating, SoundEffect.Play), all in one place like The Black Box. It's a game service like
/// the achievement service from the services tutorial, so any screen can get it. MediaPlayer only
/// plays one song at a time, so switching songs fades the old one out and the new one in.
///
/// A fight goes BeginBattle, then PlayCombat for every swing, hit and spell, then EndBattle. The
/// battle song comes in fast under the engage stinger, the map song's position is remembered, and
/// after the victory or defeat jingle (played once) the map song resumes from there.
/// MediaPlayer.Play(song, position) seeks the stream on DesktopGL, so songs can stay streamed Songs
/// instead of sound effects held in memory. The stinger and jingles are short sound effects, so
/// they start on the exact frame and can play over a song fading out.
/// </remarks>
public class AudioManager : GameComponent
{
    /// <summary>Song fade in/out time, in seconds.</summary>
    private const float FadeSeconds = 0.6f;

    /// <summary>How fast the map song fades out when a fight starts, in seconds. The battle song starts once it's gone, this far into the stinger.</summary>
    private const float BattleFadeOutSeconds = 0.4f;

    /// <summary>How fast the battle song fades in under the stinger, in seconds.</summary>
    private const float BattleFadeInSeconds = 0.3f;

    /// <summary>How fast the battle song fades out when the fight ends, before the jingle, in seconds.</summary>
    private const float JingleFadeOutSeconds = 0.3f;

    /// <summary>How slowly the map song fades back in after the jingle, in seconds.</summary>
    private const float ResumeFadeInSeconds = 1.5f;

    /// <summary>If a remembered position is this close to the end of its song, the song restarts instead, in seconds.</summary>
    private const double ResumeNearEndSeconds = 2.0;

    /// <summary>How much the battle song dips under the engage stinger, as a level (1 is no dip).</summary>
    private const float StingerDuck = 0.5f;

    /// <summary>How much the music dips under a big hit, as a level, and how long it stays down, in seconds.</summary>
    private const float ImpactDuck = 0.65f;
    private const float ImpactDuckHold = 0.2f;

    /// <summary>How long a duck takes to go fully down, and to come fully back up, in seconds.</summary>
    private const float DuckAttackSeconds = 0.04f;
    private const float DuckReleaseSeconds = 0.5f;

    /// <summary>The voice limit: at most VoicesPerKey of one combat sound and VoicesInAll total in any VoiceWindow seconds.</summary>
    private const int VoicesPerKey = 2;
    private const int VoicesInAll = 10;
    private const float VoiceWindow = 0.04f;

    /// <summary>The folder under Content with the sound effects.</summary>
    private const string SfxFolder = "Sfx/";

    /// <summary>The engage stinger's content path. It's a sound effect so it can play over the battle song.</summary>
    private const string EngageName = "Music/engage";

    /// <summary>The fight-ending jingles by track, and the one playing.</summary>
    private readonly Dictionary<Track, SoundEffect> _jingles = new();
    private SoundEffectInstance _jingle;

    private readonly Dictionary<Track, Song> _songs = new();
    private readonly Dictionary<Sfx, SoundEffect> _effects = new();

    /// <summary>The loaded takes of every combat sound, by key.</summary>
    private readonly Dictionary<string, SoundEffect[]> _combat = new();

    /// <summary>Which take each combat key plays next.</summary>
    private readonly Dictionary<string, int> _nextTake = new();

    /// <summary>When each combat key last played, oldest first, for the voice limit (seconds on _clock).</summary>
    private readonly Dictionary<string, Queue<float>> _recent = new();
    private readonly Queue<float> _recentAll = new();

    /// <summary>For pitch variation and each key's first take. Seeded so a proof run's log is the same every time.</summary>
    private readonly Random _random = new(1717);

    /// <summary>The engage stinger, or null if its file is missing.</summary>
    private SoundEffect _engage;

    /// <summary>The song playing, and the one waiting for it to finish fading out.</summary>
    private Track? _current;
    private Track? _next;

    /// <summary>Where in its song _next starts, if not from the beginning.</summary>
    private TimeSpan? _nextAt;

    /// <summary>The current song's fade level, 0 silent to 1 full.</summary>
    private float _fade;

    /// <summary>Whether the current song is fading out.</summary>
    private bool _fadingOut;

    /// <summary>How long the fade out and next fade in take, in seconds. Fight transitions are quicker than map ones.</summary>
    private float _fadeOutSeconds = FadeSeconds;
    private float _fadeInSeconds = FadeSeconds;

    /// <summary>Seconds since the game started, for the voice limit and ducks.</summary>
    private float _clock;

    /// <summary>Whether a fight is running (between BeginBattle and EndBattle).</summary>
    private bool _inBattle;

    /// <summary>The map song when the fight started and its position, to resume it afterwards.</summary>
    private Track? _zoneTrack;
    private TimeSpan _zoneAt;

    /// <summary>The song to resume once the jingle ends, and from where.</summary>
    private Track? _afterJingle;
    private TimeSpan _afterJingleAt;

    /// <summary>Seconds left in the jingle (or the old sound effect standing in for it), after which the map song comes back.</summary>
    private float _jingleLeft;

    /// <summary>How long the current song has been playing, in seconds, and where in it it started.</summary>
    /// <remarks>
    /// Together they give the song's position. MediaPlayer.PlayPosition can't be used on DesktopGL:
    /// it reports how far the stream has been read, which runs a second or two ahead of what you hear,
    /// a buffer at a time (measured 2.8 s one second after starting).
    /// </remarks>
    private float _playingFor;
    private TimeSpan _startedFrom;

    /// <summary>The music duck: current level, target level, and when it comes back up (on _clock).</summary>
    private float _duck = 1f;
    private float _duckTarget = 1f;
    private float _duckUntil;

    /// <summary>Volumes and text speed. Saved between sessions.</summary>
    public Settings Settings { get; }

    /// <summary>When true nothing plays, but every sound is still written to Log.</summary>
    /// <remarks>For the proof run so it doesn't blast music. Songs still run at zero volume and jingles still take their full length, so timing stays real.</remarks>
    public bool Silent { get; set; }

    /// <summary>Every sound requested while Silent is on, in order, so the proof run can check them.</summary>
    public List<string> Log { get; } = new();

    /// <summary>Combat keys with no loaded takes, which PlayCombat skips. Empty when every file is there.</summary>
    public List<string> MissingCombatSounds { get; } = new();

    /// <summary>Creates the manager with the settings.</summary>
    /// <param name="game">The game it belongs to.</param>
    /// <param name="settings">The volume settings.</param>
    public AudioManager(Game game, Settings settings) : base(game)
    {
        Settings = settings;
    }

    /// <summary>Loads every song and sound effect.</summary>
    /// <remarks>
    /// All loaded up front since they're small, and loading mid-game would hitch a frame. Map songs and
    /// every Sfx must exist (a missing one throws on the first frame, which means I forgot a file, not
    /// something a player can cause). Jingles, the stinger and combat takes are skipped if missing so a
    /// half-built Content folder still runs: EndBattle falls back to the old sound effects and
    /// PlayCombat to silence.
    /// </remarks>
    /// <param name="content">The content manager to load with.</param>
    public void LoadContent(ContentManager content)
    {
        foreach (Track track in Enum.GetValues<Track>())
        {
            if (!IsJingle(track))
                _songs[track] = content.Load<Song>(SongName(track));
            else if (TryLoad<SoundEffect>(content, JingleName(track)) is SoundEffect jingle)
                _jingles[track] = jingle;
        }

        foreach (Sfx sfx in Enum.GetValues<Sfx>())
            _effects[sfx] = content.Load<SoundEffect>(SfxFolder + Kebab(sfx.ToString()));

        _engage = TryLoad<SoundEffect>(content, EngageName);

        foreach (string key in CombatSounds.Keys)
        {
            var takes = new List<SoundEffect>(CombatSounds.Takes);
            for (int take = 1; take <= CombatSounds.Takes; take++)
                if (TryLoad<SoundEffect>(content, $"{CombatSounds.Folder}{key}-{take}") is SoundEffect effect)
                    takes.Add(effect);

            if (takes.Count == 0)
            {
                MissingCombatSounds.Add(key);
                continue;
            }
            _combat[key] = takes.ToArray();
            _nextTake[key] = _random.Next(takes.Count);
        }

        MediaPlayer.IsRepeating = true;
    }

    /// <summary>Starts a song, fading out the current one first. Asking for the song already playing does nothing.</summary>
    /// <remarks>
    /// Asking for a map song while fight music is playing ends the fight music quietly (no jingle), and
    /// if it's the song the fight interrupted it resumes where it was. Asking for it during the jingle
    /// lets the jingle finish, since that song is coming back anyway. Victory or Defeat plays that
    /// jingle once with nothing after it.
    /// </remarks>
    /// <param name="track">The song to play.</param>
    public void PlaySong(Track track)
    {
        if (_afterJingle == track) return;

        _afterJingle = null;
        StopJingle();
        if (IsJingle(track))
        {
            StopSong();
            PlayJingle(track);
            return;
        }

        TimeSpan? at = null;
        if (_inBattle && !IsBattleSong(track))
        {
            _inBattle = false;
            if (_zoneTrack == track) at = _zoneAt;
            _zoneTrack = null;
        }

        SwitchTo(track, at, FadeSeconds, FadeSeconds);
    }

    /// <summary>Fades out the song and plays nothing after, for a scene that needs quiet. The next PlaySong starts music again.</summary>
    public void StopSong()
    {
        _next = null;
        _nextAt = null;
        _afterJingle = null;
        StopJingle();
        if (_current is null) return;

        if (Silent) Log.Add("song none");
        _fadeOutSeconds = FadeSeconds;
        _fadingOut = true;
    }

    /// <summary>Starts fight music: the engage stinger with the battle song fading in fast under it. Remembers the map song's position for EndBattle.</summary>
    /// <remarks>A second BeginBattle before EndBattle (a retry, or a boss's own song) keeps the map song from the first one, and leaves the battle song running if it's the same.</remarks>
    /// <param name="battleTrack">The fight's song: the encounter's Music, Battle or Boss.</param>
    public void BeginBattle(Track battleTrack)
    {
        if (Silent) Log.Add("battle begin " + battleTrack);

        if (!_inBattle)
        {
            RememberZone();
            _inBattle = true;
        }
        _afterJingle = null;
        StopJingle();

        PlayStinger();
        SwitchTo(battleTrack, null, BattleFadeOutSeconds, BattleFadeInSeconds);
        if (_engage is not null) Duck(StingerDuck, (float)_engage.Duration.TotalSeconds - 0.3f);
    }

    /// <summary>Ends fight music: the battle song fades, the victory or defeat jingle plays once, then the map song resumes from where it was when the fight started.</summary>
    /// <remarks>If the jingle file is missing it plays the old turn-based Victory or GameOver sound effect instead.</remarks>
    /// <param name="won">Whether the party won.</param>
    public void EndBattle(bool won)
    {
        if (Silent) Log.Add("battle end " + (won ? "won" : "lost"));

        Track? zone = _zoneTrack;
        TimeSpan zoneAt = _zoneAt;
        if (!_inBattle && _afterJingle is Track waiting)
        {
            // A second end (a lost fight won after all): the map song still comes back after this jingle.
            zone = waiting;
            zoneAt = _afterJingleAt;
        }
        else if (!_inBattle)
        {
            zone = _current is Track now && !IsBattleSong(now) && !IsJingle(now) ? now : null;
            zoneAt = Position();
        }
        _inBattle = false;
        _zoneTrack = null;

        _next = null;
        _nextAt = null;
        if (_current is not null)
        {
            _fadeOutSeconds = JingleFadeOutSeconds;
            _fadingOut = true;
        }

        PlayJingle(won ? Track.Victory : Track.Defeat);
        _afterJingle = zone;
        _afterJingleAt = zoneAt;
    }

    /// <summary>Plays a combat sound by key (the README's "Music and sound" section lists them), cycling through its takes with a small random pitch shift.</summary>
    /// <remarks>
    /// The voice limit drops it if the same key already played twice in the last 40 ms (a multi-hit
    /// skill, or three foes hit by one sweep), or ten combat sounds have. Big ones (CombatSounds.Ducks)
    /// briefly dip the music so they stand out. Unknown keys do nothing.
    /// </remarks>
    /// <param name="soundKey">The key, like hit-axe or cast-fire.</param>
    /// <param name="pan">Left to right, -1 to 1: where on screen it happened.</param>
    /// <param name="volume">Volume before settings, 0 to 1.</param>
    /// <returns>Whether it played (or would have, when Silent).</returns>
    public bool PlayCombat(string soundKey, float pan = 0f, float volume = 1f)
    {
        if (!CombatSounds.IsKey(soundKey))
        {
            if (Silent) Log.Add($"combat {soundKey} (no such sound)");
            return false;
        }

        if (!TakeVoice(soundKey))
        {
            if (Silent) Log.Add($"combat {soundKey} (voice limit)");
            return false;
        }

        if (CombatSounds.Ducks(soundKey)) Duck(ImpactDuck, ImpactDuckHold);

        int take = 0;
        if (_combat.TryGetValue(soundKey, out SoundEffect[] takes))
        {
            take = _nextTake[soundKey];
            _nextTake[soundKey] = (take + 1) % takes.Length;
        }
        float spread = CombatSounds.PitchSpread(soundKey);
        float pitch = spread > 0f ? ((float)_random.NextDouble() * 2f - 1f) * spread : 0f;

        if (Silent)
        {
            Log.Add($"combat {soundKey} take {take + 1} pitch {pitch:+0.00;-0.00} pan {pan:+0.00;-0.00}" + (takes is null ? " (no file)" : ""));
            return takes is not null;
        }

        float level = Math.Clamp(volume * Settings.MasterVolume * Settings.SfxVolume, 0f, 1f);
        if (takes is null || level <= 0f) return false;

        return takes[take].Play(level, Math.Clamp(pitch, -1f, 1f), Math.Clamp(pan, -1f, 1f));
    }

    /// <summary>Briefly dips the music under something important.</summary>
    /// <param name="level">How far down, as a level: 0.5 is half (about -6 dB), 1 is no dip.</param>
    /// <param name="hold">How long it stays down before coming back up, in seconds.</param>
    public void Duck(float level, float hold)
    {
        _duckTarget = MathF.Min(_duckTarget, Math.Clamp(level, 0f, 1f));
        _duckUntil = MathF.Max(_duckUntil, _clock + MathF.Max(0f, hold));
    }

    /// <summary>Plays one sound effect.</summary>
    /// <param name="sfx">Which one.</param>
    /// <param name="volume">Volume before settings, 0 to 1.</param>
    /// <param name="pitch">Pitch shift, -1 to 1 (one octave either way).</param>
    /// <param name="pan">Left to right, -1 to 1.</param>
    public void Play(Sfx sfx, float volume = 1f, float pitch = 0f, float pan = 0f)
    {
        if (Silent)
        {
            Log.Add("sfx " + sfx);
            return;
        }

        float level = Math.Clamp(volume * Settings.MasterVolume * Settings.SfxVolume, 0f, 1f);
        if (!_effects.TryGetValue(sfx, out SoundEffect effect) || level <= 0f) return;

        effect.Play(level, Math.Clamp(pitch, -1f, 1f), Math.Clamp(pan, -1f, 1f));
    }

    /// <summary>Runs the fades and ducks, and switches back to the map song when a jingle ends.</summary>
    /// <param name="gameTime">The frame's timing.</param>
    public override void Update(GameTime gameTime)
    {
        float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _clock += seconds;
        if (_current is not null) _playingFor += seconds;

        if (_fadingOut)
        {
            _fade = MathF.Max(0f, _fade - seconds / _fadeOutSeconds);

            if (_fade <= 0f)
            {
                _fadingOut = false;
                MediaPlayer.Stop();
                _current = null;

                if (_next is Track next)
                {
                    TimeSpan? at = _nextAt;
                    _next = null;
                    _nextAt = null;
                    Start(next, at);
                }
            }
        }
        else if (_current is not null)
        {
            _fade = MathF.Min(1f, _fade + seconds / _fadeInSeconds);
        }

        if (_jingleLeft > 0f)
        {
            if (_jingle is not null) _jingle.Volume = JingleLevel();
            _jingleLeft -= seconds;
            if (_jingleLeft <= 0f) ResumeAfterJingle();
        }

        if (_clock >= _duckUntil) _duckTarget = 1f;
        if (_duck > _duckTarget) _duck = MathF.Max(_duckTarget, _duck - seconds / DuckAttackSeconds);
        else _duck = MathF.Min(_duckTarget, _duck + seconds / DuckReleaseSeconds);

        MediaPlayer.Volume = Silent ? 0f : Settings.MasterVolume * Settings.MusicVolume * _fade * _duck;

        base.Update(gameTime);
    }

    /// <summary>Switches to a song: nothing if it's already playing, right away if nothing is, otherwise after the current one fades out.</summary>
    /// <param name="track">The song.</param>
    /// <param name="at">Where in it to start, or null for the beginning.</param>
    /// <param name="fadeOut">Fade out time for the current song, in seconds.</param>
    /// <param name="fadeIn">Fade in time for the new one, in seconds.</param>
    private void SwitchTo(Track track, TimeSpan? at, float fadeOut, float fadeIn)
    {
        _fadeInSeconds = fadeIn;

        // Already playing this one (even if fading out), so bring it back up instead of restarting it.
        if (_current == track)
        {
            _next = null;
            _nextAt = null;
            _fadingOut = false;
            return;
        }

        if (_next == track) return;

        if (Silent) Log.Add("song " + track + (at is TimeSpan from ? $" from {from.TotalSeconds:0.0} s" : ""));

        if (_current is null)
        {
            Start(track, at);
            return;
        }

        _next = track;
        _nextAt = at;
        _fadeOutSeconds = fadeOut;
        _fadingOut = true;
    }

    /// <summary>Starts a song at 0 volume, from the beginning or a remembered position. Update fades it in.</summary>
    /// <param name="track">The song.</param>
    /// <param name="at">Where to start, or null for the beginning.</param>
    private void Start(Track track, TimeSpan? at = null)
    {
        if (!_songs.TryGetValue(track, out Song song)) return;

        _current = track;
        _fade = 0f;
        _playingFor = 0f;
        MediaPlayer.Volume = 0f;

        TimeSpan from = at ?? TimeSpan.Zero;
        if (from > TimeSpan.Zero && song.Duration > TimeSpan.Zero)
        {
            from = TimeSpan.FromTicks(from.Ticks % song.Duration.Ticks);
            if ((song.Duration - from).TotalSeconds < ResumeNearEndSeconds) from = TimeSpan.Zero;
        }

        _startedFrom = from;
        if (from > TimeSpan.Zero) MediaPlayer.Play(song, from);
        else MediaPlayer.Play(song);
    }

    /// <summary>Plays a jingle once over whatever song is fading out, at music volume. Falls back to the old turn-based Victory or GameOver sound effect if the file is missing.</summary>
    /// <param name="track">Victory or Defeat.</param>
    private void PlayJingle(Track track)
    {
        StopJingle();
        if (Silent) Log.Add("jingle " + track + (_jingles.ContainsKey(track) ? "" : " (no file)"));

        if (!_jingles.TryGetValue(track, out SoundEffect jingle))
        {
            Sfx fallback = track == Track.Victory ? Sfx.Victory : Sfx.GameOver;
            Play(fallback);
            _jingleLeft = _effects.TryGetValue(fallback, out SoundEffect effect) ? MathF.Max(0.1f, (float)effect.Duration.TotalSeconds) : 0.1f;
            return;
        }

        _jingleLeft = MathF.Max(0.1f, (float)jingle.Duration.TotalSeconds);
        if (Silent) return;
        _jingle = jingle.CreateInstance();
        _jingle.IsLooped = false;
        _jingle.Volume = JingleLevel();
        _jingle.Play();
    }

    /// <summary>Stops a jingle early, when something needs different music.</summary>
    private void StopJingle()
    {
        _jingleLeft = 0f;
        if (_jingle is null) return;
        _jingle.Stop();
        _jingle.Dispose();
        _jingle = null;
    }

    /// <summary>Jingle volume: the music volume, without the fade or duck.</summary>
    private float JingleLevel() => Math.Clamp(Settings.MasterVolume * Settings.MusicVolume, 0f, 1f);

    /// <summary>The jingle is done, so the map song slowly fades back in from where it was.</summary>
    private void ResumeAfterJingle()
    {
        _jingleLeft = 0f;
        if (_jingle is not null)
        {
            _jingle.Dispose();
            _jingle = null;
        }
        if (_afterJingle is not Track zone) return;

        _afterJingle = null;
        if (Silent) Log.Add("jingle over");
        SwitchTo(zone, _afterJingleAt, FadeSeconds, ResumeFadeInSeconds);
    }

    /// <summary>Remembers the map song and its position as a fight starts. A song still waiting to start counts, from where it was going to start.</summary>
    private void RememberZone()
    {
        if (_afterJingle is Track waiting)
        {
            // Straight into another fight during the last one's jingle: the same map song is still the one to return to.
            _zoneTrack = waiting;
            _zoneAt = _afterJingleAt;
        }
        else if (_next is Track queued && !IsBattleSong(queued) && !IsJingle(queued))
        {
            _zoneTrack = queued;
            _zoneAt = _nextAt ?? TimeSpan.Zero;
        }
        else if (_current is Track now && !IsBattleSong(now) && !IsJingle(now))
        {
            _zoneTrack = now;
            _zoneAt = Position();
        }
        else
        {
            _zoneTrack = null;
            _zoneAt = TimeSpan.Zero;
        }

        if (Silent && _zoneTrack is Track zone) Log.Add($"remember {zone} at {_zoneAt.TotalSeconds:0.0} s");
    }

    /// <summary>Plays the engage stinger at music volume, since it's part of the score.</summary>
    private void PlayStinger()
    {
        if (Silent)
        {
            Log.Add(_engage is null ? "stinger engage (no file)" : "stinger engage");
            return;
        }
        if (_engage is null) return;

        float level = Math.Clamp(Settings.MasterVolume * Settings.MusicVolume, 0f, 1f);
        if (level > 0f) _engage.Play(level, 0f, 0f);
    }

    /// <summary>Uses up a voice for a combat sound if the limit allows it.</summary>
    /// <param name="key">The sound's key.</param>
    private bool TakeVoice(string key)
    {
        if (!_recent.TryGetValue(key, out Queue<float> times)) _recent[key] = times = new Queue<float>();
        float since = _clock - VoiceWindow;
        while (times.Count > 0 && times.Peek() <= since) times.Dequeue();
        while (_recentAll.Count > 0 && _recentAll.Peek() <= since) _recentAll.Dequeue();

        if (times.Count >= VoicesPerKey || _recentAll.Count >= VoicesInAll) return false;

        times.Enqueue(_clock);
        _recentAll.Enqueue(_clock);
        return true;
    }

    /// <summary>The current song's position: start point plus time played, wrapped by its length if it looped.</summary>
    private TimeSpan Position()
    {
        if (_current is not Track track || !_songs.TryGetValue(track, out Song song)) return TimeSpan.Zero;

        TimeSpan at = _startedFrom + TimeSpan.FromSeconds(_playingFor);
        return song.Duration > TimeSpan.Zero ? TimeSpan.FromTicks(at.Ticks % song.Duration.Ticks) : at;
    }

    /// <summary>Whether a song is a fight song, which a fight never resumes.</summary>
    /// <param name="track">The song.</param>
    private static bool IsBattleSong(Track track) => track is Track.Battle or Track.Boss;

    /// <summary>Whether a song is a jingle that plays once.</summary>
    /// <param name="track">The song.</param>
    private static bool IsJingle(Track track) => track is Track.Victory or Track.Defeat;

    /// <summary>Loads content, or returns null if the file is missing.</summary>
    /// <param name="content">The content manager.</param>
    /// <param name="name">The asset name.</param>
    private static T TryLoad<T>(ContentManager content, string name) where T : class
    {
        try
        {
            return content.Load<T>(name);
        }
        catch (ContentLoadException)
        {
            return null;
        }
    }

    /// <summary>The content name for a song. Files are named after the song, not the screen, so they're listed here.</summary>
    /// <remarks>Throws for a track with no file, which happens in LoadContent on the first frame. That means I forgot a line here, not something a player can cause.</remarks>
    /// <param name="track">The song.</param>
    private static string SongName(Track track) => track switch
    {
        Track.Title => "Music/embers",
        Track.Exploring => "Music/hearthsmoke",
        Track.Underground => "Music/cold-stone",
        Track.Sea => "Music/salt-and-lanterns",
        Track.Meadow => "Music/meadowlark",
        Track.Court => "Music/sunspire",
        Track.Battle => "Music/steel",
        Track.Boss => "Music/the-hunger",
        _ => throw new ArgumentOutOfRangeException(nameof(track), track, "There's no song file for this track."),
    };

    /// <summary>The content name for a jingle. They're sound effects next to the songs.</summary>
    /// <param name="track">Victory or Defeat.</param>
    private static string JingleName(Track track) => track == Track.Victory ? "Music/victory" : "Music/defeat";

    /// <summary>Turns an enum name into its file name, like MenuMove to menu-move.</summary>
    /// <param name="name">The PascalCase name.</param>
    private static string Kebab(string name)
    {
        var kebab = new StringBuilder(name.Length + 4);
        for (int i = 0; i < name.Length; i++)
        {
            if (char.IsUpper(name[i]) && i > 0) kebab.Append('-');
            kebab.Append(char.ToLowerInvariant(name[i]));
        }
        return kebab.ToString();
    }
}
