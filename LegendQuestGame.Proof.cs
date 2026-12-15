using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LegendQuest.Characters;
using LegendQuest.Rules;
using LegendQuest.Save;
using LegendQuest.Screens;
using LegendQuest.StateManagement;
using LegendQuest.Tutorial;
using LegendQuest.World;

namespace LegendQuest;

/// <summary>
/// The proof run: plays through the screens by itself, saves a picture of each, and quits.
/// </summary>
/// <remarks>
/// Same harness as The Black Box. It goes through the game like a player, using a scratch save
/// folder inside the pictures folder so it never touches a real slot. It's silent: every sound that
/// would play is written to audio.log with its frame. Screens with their own schedule get their own
/// frame count once they open.
/// </remarks>
public partial class LegendQuestGame
{
    /// <summary>Where the pictures go, or null in normal play.</summary>
    public string ProofDirectory { get; init; }

    /// <summary>Whether this is the creation screen tour: every option of every row, a picture of each, then quit.</summary>
    public bool ProofTour { get; init; }

    /// <summary>The tour's steps (each ending with the picture to take), frames since the last picture, and the picture it's waiting to take.</summary>
    private IEnumerator<string> _tour;
    private int _tourFrames = -2;
    private string _tourShot;

    /// <summary>Min and max frames the tour waits for a change to show before its picture.</summary>
    private const int TourLeast = 5, TourMost = 600;

    /// <summary>The part of the run to stop after, so I can check one part without the rest. Done runs everything.</summary>
    public ProofStage ProofLast { get; init; } = ProofStage.Done;

    /// <summary>The starting seed for zone dice in the proof run, so every run plays out the same.</summary>
    private const int ProofCombatSeed = 1;

    /// <summary>Max fights the run can lose and retry before deciding one is too hard. Story fights are tuned for 80-92 wins in 100 and the boss for 65-80, so a few losses are just bad luck.</summary>
    private const int ProofMostLosses = 5;

    /// <summary>Losses before the run retries a fight on Story difficulty, like a player would.</summary>
    private const int ProofStoryAfter = 2;

    /// <summary>How many fights the run has lost so far.</summary>
    private int _proofLosses;

    // Menu timings in frames. Each menu gets time to fade in before its picture.
    private const int ProofTitleShot = 60;
    private const int ProofOptionsOpen = 61;
    private const int ProofOptionsShot = 85;
    private const int ProofOptionsClose = 86;
    private const int ProofLoadOpen = 105;
    private const int ProofLoadShot = 130;
    private const int ProofEraseAsk = 131;
    private const int ProofEraseAskShot = 140;
    private const int ProofEraseSure = 141;
    private const int ProofErasedShot = 150;
    private const int ProofLoadClose = 151;
    private const int ProofNewOpen = 170;
    private const int ProofNewShot = 195;
    private const int ProofNewClose = 196;
    private const int ProofNewGame = 215;

    /// <summary>The frame the new game flow (slots to ship) ends on, counted from its start.</summary>
    private const int ProofNewGameEnd = 491;

    /// <summary>The slot the proof run breaks on purpose and then erases.</summary>
    private const int ProofBrokenSlot = 1;

    /// <summary>How long the title gets to settle after the loading screen, and when the slots open over it.</summary>
    private const int ProofSettle = 60;
    private const int ProofSlotsAgainOpen = ProofSettle + 1;
    private const int ProofSlotsAgainShot = ProofSettle + 26;

    /// <summary>The proof run's current frame, which drives its schedule.</summary>
    private int _proofFrame;

    /// <summary>Whether a frame has been drawn since the schedule last advanced.</summary>
    /// <remarks>
    /// Saving a PNG stalls the fixed timestep, which then catches up with a burst of Updates and no
    /// Draw in between. The Black Box's first version lost pictures to that, so the schedule only
    /// counts drawn frames.
    /// </remarks>
    private bool _proofDrawn = true;

    /// <summary>The file the next frame gets saved to, or null.</summary>
    private string _proofPending;

    /// <summary>The current part of the run, the screen whose schedule is running, and the frame that screen opened on.</summary>
    private ProofStage _proofStage = ProofStage.Menus;
    private GameScreen _proofSubject;
    private int _proofSubjectStart;

    /// <summary>The frame the run started waiting for the current part's screen to open.</summary>
    private int _proofWaitStart;

    /// <summary>Max drawn frames to wait for a part's screen to open: half a minute, way longer than any loading screen.</summary>
    private const int ProofLostFrames = 1800;

    /// <summary>Every sound the run played, by frame. Written out at the end.</summary>
    private readonly StringBuilder _proofAudio = new();
    private int _proofAudioSeen;

    /// <summary>Mutes the run, makes it ignore the real devices, and gives it a scratch save folder with one of every kind of slot.</summary>
    /// <remarks>The scratch folder is wiped first so every run starts from the same slots.</remarks>
    private void BeginProof()
    {
        _audio.Silent = true;
        SettingsStore.ReadOnly = true;
        _screenManager.IgnoreWindowFocus = true;
        _screenManager.Input.IgnoreDevices = true;

        // Tips are off for the run: the pictures show the game after you've seen them, and a tip card would
        // catch the run's key presses. A proof step can still show one.
        Tutorials.Quiet = true;

        // Fights are random like any other, so a run could lose one. A fixed seed makes every run fight the
        // same way and produce the same pictures.
        ExploreScreen.ProofSeed = ProofCombatSeed;

        string saves = Path.Combine(ProofDirectory, "saves");
        if (Directory.Exists(saves)) Directory.Delete(saves, recursive: true);
        SaveSystem.Folder = saves;

        SaveSystem.Write(0, new SaveData { ZoneId = "questeria", PlaytimeSeconds = 4320 });
        SaveSystem.Write(SaveSystem.QuickSlot, new SaveData { ZoneId = "barrow", PlaytimeSeconds = 2840 });
        File.WriteAllText(SaveSystem.PathFor(ProofBrokenSlot), "{ this was never a save");
        BeginHudProof();
        BeginArenaProof();

        // The Moves part runs by itself, so it starts right away instead of after the rest.
        if (ProofLast == ProofStage.Moves) _proofStage = ProofStage.Moves;
        if (ProofLast == ProofStage.Rooms) _proofStage = ProofStage.Rooms;
        if (ProofLast == ProofStage.Sprites) _proofStage = ProofStage.Sprites;
        if (ProofLast == ProofStage.People) _proofStage = ProofStage.People;
        if (ProofLast == ProofStage.Cast) _proofStage = ProofStage.Cast;
        if (ProofLast == ProofStage.Quests) _proofStage = ProofStage.Quests;
        if (ProofLast == ProofStage.Paintings) _proofStage = ProofStage.Paintings;
    }

    /// <summary>Runs the proof schedule, one drawn frame at a time.</summary>
    private void UpdateProof()
    {
        if (ProofDirectory is null) return;
        if (!_proofDrawn) return;

        _proofDrawn = false;
        _proofFrame++;
        ExploreScreen.ProofFrame = _proofFrame;
        RecordProofAudio();

        ProofStage was = _proofStage;
        RunProofStage();
        if (was == ProofLast && _proofStage != was) _proofStage = ProofStage.Done;
    }

    /// <summary>One frame of the current part of the run.</summary>
    private void RunProofStage()
    {
        switch (_proofStage)
        {
            case ProofStage.Menus:
                _proofPending = ProofMenus();
                break;

            case ProofStage.Creation:
                _proofPending = ProofNewGameFlow();
                break;

            case ProofStage.Voyage:
                _proofPending = RunZone("gulls-wager", ProofStage.Docks);
                break;

            case ProofStage.Docks:
                _proofPending = RunZone("docks", ProofStage.Questeria);
                break;

            case ProofStage.Questeria:
                _proofPending = RunZone("questeria", ProofStage.Flagon);
                break;

            case ProofStage.Flagon:
                _proofPending = RunZone("gilded-flagon", ProofStage.QuesteriaOut);
                break;

            case ProofStage.QuesteriaOut:
                _proofPending = RunZone("questeria", ProofStage.Road);
                break;

            case ProofStage.Road:
                _proofPending = RunZone("road", ProofStage.QuesteriaAgain);
                break;

            case ProofStage.QuesteriaAgain:
                _proofPending = RunZone("questeria", ProofStage.RoadAgain);
                break;

            case ProofStage.RoadAgain:
                _proofPending = RunZone("road", ProofStage.Mirewood);
                break;

            case ProofStage.Mirewood:
                _proofPending = RunZone("mirewood", ProofStage.Quarry);
                break;

            case ProofStage.Quarry:
                _proofPending = RunZone("mirewood-quarry", ProofStage.MirewoodCamp);
                break;

            case ProofStage.MirewoodCamp:
                _proofPending = RunZone("mirewood", ProofStage.QuesteriaPaid);
                break;

            case ProofStage.QuesteriaPaid:
                _proofPending = RunZone("questeria", ProofStage.Thornbridge);
                break;

            case ProofStage.Thornbridge:
                _proofPending = RunZone("thornbridge", ProofStage.QuesteriaMessenger);
                break;

            case ProofStage.QuesteriaMessenger:
                _proofPending = RunZone("questeria", ProofStage.FlagonElara);
                break;

            case ProofStage.FlagonElara:
                _proofPending = RunZone("gilded-flagon", ProofStage.QuesteriaVault);
                break;

            case ProofStage.QuesteriaVault:
                _proofPending = RunZone("questeria", ProofStage.Vault);
                break;

            case ProofStage.Vault:
                _proofPending = RunZone("old-crown-vault", ProofStage.QuesteriaKeep);
                break;

            case ProofStage.QuesteriaKeep:
                _proofPending = RunZone("questeria", ProofStage.Keep);
                break;

            case ProofStage.Keep:
                _proofPending = RunZone("sunspire-keep", ProofStage.QuesteriaDocks);
                break;

            case ProofStage.QuesteriaDocks:
                _proofPending = RunZone("questeria", ProofStage.DocksAnvil);
                break;

            case ProofStage.DocksAnvil:
                _proofPending = RunZone("docks", ProofStage.Anvil);
                break;

            case ProofStage.Anvil:
                _proofPending = RunZone("rusty-anvil", ProofStage.FlagonCamp);
                break;

            case ProofStage.FlagonCamp:
                _proofPending = RunZone("gilded-flagon", ProofStage.RoadToBarrow);
                break;

            case ProofStage.RoadToBarrow:
                _proofPending = RunZone("road", ProofStage.Barrow);
                break;

            case ProofStage.Barrow:
                _proofPending = RunZone("barrow", ProofStage.TitleAgain);
                break;

            case ProofStage.TitleAgain:
                _proofPending = RunSubject<TitleScreen>(_ => ProofTitleAgain(), ProofSlotsAgainShot, ProofStage.Done, null);
                break;

            case ProofStage.Hud:
                _proofPending = ProofHud();
                break;

            case ProofStage.Moves:
                _proofPending = ProofMoves();
                break;

            case ProofStage.Rooms:
                _proofPending = ProofRooms();
                break;

            case ProofStage.Sprites:
                _proofPending = ProofSprites();
                break;

            case ProofStage.Paintings:
                _proofPending = ProofPaintings();
                break;

            case ProofStage.People:
                _proofPending = ProofPeople();
                break;

            case ProofStage.Cast:
                _proofPending = ProofCast();
                break;

            case ProofStage.Arena:
            case ProofStage.Boss:
            case ProofStage.Classes:
            case ProofStage.Advanced:
            case ProofStage.Trainers:
                _proofPending = ProofArena();
                break;

            case ProofStage.Quests:
                _proofPending = ProofQuests();
                break;

            default:
                File.WriteAllText(Path.Combine(ProofDirectory, "audio.log"), _proofAudio.ToString());
                WriteFrameTimes();
                Exit();
                break;
        }
    }

    /// <summary>The title, options over it, the slots both ways (with an erase), then a new game.</summary>
    private string ProofMenus()
    {
        switch (_proofFrame)
        {
            case ProofTitleShot:
                return "title.png";

            case ProofOptionsOpen:
                _screenManager.AddScreen(new OptionsScreen());
                return null;

            case ProofOptionsShot:
                return "options.png";

            case ProofLoadOpen:
                _screenManager.AddScreen(new SaveSlotScreen(SlotPurpose.Load));
                return null;

            case ProofLoadShot:
                return "slots-load.png";

            // Erase the broken slot like a player would: ERASE, then SURE?.
            case ProofEraseAsk:
            case ProofEraseSure:
                Find<SaveSlotScreen>()?.ProofErase(ProofBrokenSlot);
                return null;

            case ProofEraseAskShot:
                return "slots-erase-asking.png";

            case ProofErasedShot:
                return "slots-erased.png";

            case ProofNewOpen:
                _screenManager.AddScreen(new SaveSlotScreen(SlotPurpose.NewGame));
                return null;

            case ProofNewShot:
                return "slots-new.png";

            case ProofOptionsClose:
            case ProofLoadClose:
            case ProofNewClose:
                foreach (GameScreen screen in _screenManager.GetScreens())
                    if (screen is OptionsScreen or SaveSlotScreen) screen.ExitScreen();
                return null;

            // Start a new game in the first slot, the same way the slots screen hands it to the creation screen.
            case ProofNewGame:
                CharacterCreationScreen.Begin(_screenManager, 0);
                _proofStage = ProofStage.Creation;
                _proofSubjectStart = _proofFrame;
                return null;

            default:
                return null;
        }
    }

    /// <summary>
    /// One frame of the tour: applies the next step's changes, then once the figure updates (or it has
    /// waited long enough) returns its picture name. It leaves one frame after a picture before the
    /// next step so the picture matches. When the steps run out the run is done.
    /// </summary>
    private string ProofTourStep(CharacterCreationScreen creation)
    {
        if (creation is null) return null;
        _tour ??= Tour(creation).GetEnumerator();
        _tourFrames++;
        if (_tourFrames < 0) return null;
        if (_tourFrames == 0)
        {
            if (!_tour.MoveNext())
            {
                _proofStage = ProofStage.Done;
                return null;
            }
            _tourShot = _tour.Current;
            return null;
        }
        if (_tourFrames < TourLeast || !creation.ProofSettled && _tourFrames < TourMost) return null;
        _tourFrames = -2;
        return _tourShot;
    }

    /// <summary>
    /// The tour: every tab, every painted face, then on one male and one female face every hair, every
    /// skin, hair and eye swatch, and every extra. Then edge cases: a beard kept through a switch to a
    /// female face, min and max height and build, every people and class, armor dyes and hiding, RANDOM
    /// ten times, and turned around.
    /// </summary>
    private static IEnumerable<string> Tour(CharacterCreationScreen c)
    {
        static string Slug(string label) => label.ToLowerInvariant().Replace(' ', '-');
        c.ProofType("Caleb");
        for (int page = 0; page < 4; page++)
        {
            if (!c.ProofHasPage(page)) continue;
            c.ProofPage(page);
            yield return $"tab-{page}.png";
        }

        c.ProofPage(1);
        int faces = c.ProofOptionCount(c.ProofFindRow("FACE"));
        for (int face = 0; face < faces; face++)
        {
            c.ProofPick(c.ProofFindRow("FACE"), face);
            yield return $"face-{face:00}.png";
        }

        // One male and one female face. The male faces are the first half.
        int men = faces / 2;
        foreach ((int face, string who) in new[] { (Math.Min(3, men), "m"), (men + Math.Min(3, faces - 1 - men), "f") })
        {
            c.ProofPage(1);
            c.ProofPick(c.ProofFindRow("FACE"), face);
            int hairs = c.ProofOptionCount(c.ProofFindRow("HAIR"));
            for (int hair = 0; hair < hairs; hair++)
            {
                c.ProofPick(c.ProofFindRow("HAIR"), hair);
                yield return $"hair-{who}-{hair:00}.png";
            }
            c.ProofPick(c.ProofFindRow("HAIR"), Math.Min(12, hairs - 1));
            foreach (string label in new[] { "SKIN", "HAIR COLOUR", "EYES" })
            {
                int swatches = c.ProofOptionCount(c.ProofFindRow(label));
                for (int swatch = 1; swatch < swatches; swatch++)
                {
                    c.ProofPick(c.ProofFindRow(label), swatch);
                    yield return $"swatch-{who}-{Slug(label)}-{swatch:00}.png";
                }
                c.ProofPick(c.ProofFindRow(label), 0);
            }

            c.ProofPage(2);
            yield return $"extras-{who}.png";
            for (int row = 0; row < c.ProofRowCount; row++)
            {
                string label = c.ProofRowLabel(row);
                int options = c.ProofOptionCount(row);
                for (int option = 1; option < options; option++)
                {
                    c.ProofPick(row, option);
                    yield return $"extra-{who}-{Slug(label)}-{option:00}.png";
                }
                c.ProofPick(row, 0);
            }
        }

        // A bearded man with an earring, then a female face picked: the beard goes, the earring stays.
        c.ProofPage(1);
        c.ProofPick(c.ProofFindRow("FACE"), Math.Min(5, men));
        c.ProofPage(2);
        c.ProofPick(c.ProofFindRow("BEARD"), 8);
        c.ProofPick(c.ProofFindRow("EARRINGS"), 2);
        yield return "edge-bearded-man.png";
        c.ProofPage(1);
        c.ProofPick(c.ProofFindRow("FACE"), men + 2);
        yield return "edge-then-woman-look.png";
        c.ProofPage(2);
        yield return "edge-then-woman-extras.png";
        c.ProofPage(1);
        c.ProofPick(c.ProofFindRow("FACE"), Math.Min(5, men));
        c.ProofPage(2);
        yield return "edge-back-to-man-extras.png";
        c.ProofPick(c.ProofFindRow("BEARD"), 0);
        c.ProofPick(c.ProofFindRow("EARRINGS"), 0);

        // Height and build pushed past their ends with the arrow keys.
        c.ProofPage(1);
        foreach ((string label, int step, string name) in new[] { ("HEIGHT", -1, "shortest"), ("HEIGHT", 1, "tallest"), ("BUILD", -1, "slightest"), ("BUILD", 1, "broadest") })
        {
            for (int i = 0; i < 12; i++) c.ProofAdjust(c.ProofFindRow(label), step);
            yield return $"edge-{name}.png";
            for (int i = 0; i < 12; i++) c.ProofAdjust(c.ProofFindRow(label), -step);
            c.ProofPick(c.ProofFindRow(label), c.ProofOptionCount(c.ProofFindRow(label)) / 2);
        }

        // Every people and every class.
        c.ProofPage(0);
        for (int people = 0; people < Enum.GetValues<Ancestry>().Length; people++)
        {
            c.ProofAdjust(c.ProofFindRow("PEOPLE"), 1);
            yield return $"people-{people:00}.png";
        }
        for (int cls = 0; cls < ClassCatalog.BaseClasses; cls++)
        {
            c.ProofAdjust(c.ProofFindRow("CLASS"), 1);
            yield return $"class-{cls:00}.png";
        }

        // Armor dyes, and the helmet and cape hidden, if the ARMOR tab has those rows.
        c.ProofPage(3);
        foreach ((string label, int option) in new[] { ("BASE", 3), ("TRIM", 9), ("BASE", 12), ("TRIM", 2) })
        {
            if (c.ProofFindRow(label) < 0) continue;
            c.ProofPick(c.ProofFindRow(label), option);
            yield return $"armor-{Slug(label)}-{option:00}.png";
        }
        if (c.ProofHasPage(3))
        {
            c.ProofAdjust(c.ProofFindRow("HELM"), 1);
            c.ProofAdjust(c.ProofFindRow("CAPE"), 1);
            yield return "armor-hidden.png";
        }

        for (int roll = 0; roll < 10; roll++)
        {
            c.ProofPage(roll % 4);
            c.ProofRandom();
            yield return $"random-{roll:00}.png";
        }
        c.ProofTurn();
        yield return "turned.png";
        for (int action = 1; action <= 3; action++)
        {
            c.ProofPreview(action);
            yield return $"preview-{action}.png";
        }

        // Kneeling and sitting in their own clothes: a skirt or coat tails should bunch up, not clip through the deck.
        c.ProofPreview(0);
        foreach (string clip in new[] { "kneel", "sit", "block" })
        {
            c.ProofClip(clip);
            yield return $"clip-{clip}.png";
        }
    }

    /// <summary>A new game from the slots to the ship: the Prologue card, making you (every tab), what drives you, making the Soul-Bound from the memory, what you remember, and the red moon.</summary>
    /// <remarks>Every step goes through the screens' own proof hooks, so it runs the same code as a player's keys and clicks.</remarks>
    private string ProofNewGameFlow()
    {
        int frame = Frame();
        DialogueScreen talk = Find<DialogueScreen>();
        CharacterCreationScreen creation = Find<CharacterCreationScreen>();

        switch (frame)
        {
            // The card's two lines, each fully shown as it comes. Its fade in from black is skipped like
            // Escape would, so the first line is up in time for its picture.
            case 39:
                talk?.ProofSkip();
                return null;

            case 40:
                return "prologue-card.png";

            case 41:
            case 42:
                talk?.ProofAdvance();
                return null;

            case 90:
                return "create.png";

            case > 90 when ProofTour:
                return ProofTourStep(creation);

            case 91:
                creation?.ProofType("Caleb");
                creation?.ProofLook(new CharacterLook { Skin = 2, Face = 2, Eyes = 2, Hair = 2, HairColour = 3, Shirt = 1, Vest = 3, Legs = 1, LegsColour = 5, Cloak = 2, Portrait = "face-m03", BaseTint = 12, TrimTint = 5, HairPart = "hair-17",
                    Extras = new Dictionary<string, string> { ["beard"] = "beard-01" } }, ClassId.Rogue);
                return null;

            case 110:
                return "create-who.png";

            case 111:
                creation?.ProofPage(1);
                creation?.ProofPreview(1);
                return null;

            case 130:
                return "create-face.png";

            // The HAIR row grid: him in each hair. Then taller and broader with the HEIGHT slider below the
            // rows, then back to normal.
            case 131:
                creation?.ProofShape(0, 0, row: 1);
                return null;

            case 135:
                return "create-hair.png";

            case 136:
                creation?.ProofShape(3, 2, row: 5);
                return null;

            case 140:
                return "create-height.png";

            // FEATURES: the BEARD row grid, him with each beard.
            case 141:
                creation?.ProofShape(0, 0, row: 0);
                creation?.ProofPage(2);
                creation?.ProofShape(0, 0, row: 0);
                return null;

            case 145:
                return "create-features.png";

            // Casting, on the ARMOR tab if it has rows. A hero drawn from a painted look sheet has none,
            // so the tab isn't there and this stays on EXTRAS.
            case 146:
                creation?.ProofPage(3);
                creation?.ProofPreview(3);
                return null;

            case 150:
                return creation?.ProofHasPage(3) == true ? "create-dress.png" : "create-cast.png";

            case 151:
                creation?.ProofBegin();
                return null;

            // The narrator names you, then asks what drives you: witty.
            case 190:
                talk?.ProofAdvance();
                return null;

            case 191:
                talk?.ProofAdvance();
                return null;

            case 230:
                return "prologue-voice.png";

            case 231:
                talk?.ProofChoose(2);
                return null;

            // The narrator's answer to it, then on to the Soul-Bound. The second advance is for a line that
            // wasn't up yet when the first one came; once the scene's over they do nothing.
            case 240:
                talk?.ProofFinishLine();
                return null;

            case 241:
                return "prologue-voice-reply.png";

            case 242:
            case 243:
                talk?.ProofAdvance();
                return null;

            // The Soul-Bound, remembered: nameless at first, then Linnet, a Sylvan, she/her.
            case 290:
                return "create-soulbound.png";

            case 291:
                creation?.ProofType("Linnet");
                creation?.ProofPronouns(Pronouns.She);
                creation?.ProofLook(new CharacterLook { Ancestry = Ancestry.Sylvan, Skin = 1, Face = 2, Eyes = 4, Hair = 4, HairColour = 4, Shirt = 2, Vest = 1, LegsColour = 2, Cloak = 3, Portrait = "face-f05", HairTint = 12, EyeTint = 8, BaseTint = 7, TrimTint = 17 }, ClassId.Druid);
                return null;

            case 320:
                return "create-soulbound-named.png";

            case 321:
                creation?.ProofBegin();
                return null;

            // The pier's two lines, Corra's two (the second asks what you remember: that she always wanted
            // more), the narrator's answer, the red moon, the oath, and the mark.
            case 356:
                return "prologue-pier-storm.png";

            case 360:
            case 361:
            case 362:
            case 363:
                talk?.ProofAdvance();
                return null;

            // Corra's first line fades to the pier fire. Skip the fade like Escape so the steps below stay on time.
            case 364:
                talk?.ProofSkip();
                return null;

            case 398:
                talk?.ProofFinishLine();
                return null;

            case 399:
                return "prologue-corra.png";

            case 400:
                talk?.ProofAdvance();
                return null;

            case 420:
                talk?.ProofFinishLine();
                return null;

            case 422:
                return "prologue-memory.png";

            case 423:
                talk?.ProofChoose(1);
                return null;

            case 440:
                talk?.ProofFinishLine();
                return null;

            case 441:
                return "prologue-memory-reply.png";

            case 442:
                talk?.ProofAdvance();
                return null;

            case 475:
                talk?.ProofFinishLine();
                return null;

            case 485:
                return "prologue-red-moon.png";

            case 486:
            case 487:
            case 488:
            case 489:
            case 490:
                talk?.ProofAdvance();
                return null;

            case ProofNewGameEnd:
                _proofStage = ProofStage.Voyage;
                _proofSubject = null;
                return null;

            default:
                return null;
        }
    }

    /// <summary>Back on the title: a picture of it, then the load slots, which should have the autosave from the barrow.</summary>
    private string ProofTitleAgain()
    {
        switch (Frame())
        {
            case ProofSettle:
                return "title-again.png";

            case ProofSlotsAgainOpen:
                _screenManager.AddScreen(new SaveSlotScreen(SlotPurpose.Load));
                return null;

            case ProofSlotsAgainShot:
                return "slots-autosave.png";

            default:
                return null;
        }
    }

    /// <summary>Runs one zone visit: waits for that zone's screen, then runs its beats for this stage until it leaves the zone or hits ExploreScreen.ProofVisitEnd.</summary>
    /// <param name="zoneId">The zone the visit is in.</param>
    /// <param name="next">Which part comes next.</param>
    private string RunZone(string zoneId, ProofStage next)
    {
        if (Find<GameOverScreen>() is GameOverScreen over)
        {
            FightAgain(over);
            return null;
        }

        ProofStage stage = _proofStage;
        return RunSubject<ExploreScreen>(ExploreStep, ExploreScreen.ProofVisitEnd, next, s => s.ZoneId == zoneId);

        // The part's frame count pauses during a fight. A fight takes as long as its dice say and nothing
        // in the schedule waits on it, so it picks up where it left off.
        string ExploreStep(ExploreScreen screen)
        {
            if (screen.ProofInFight) _proofSubjectStart++;
            return screen.ProofStep(Frame(), stage);
        }
    }

    /// <summary>
    /// Retries a lost fight like a player would: RETRY THE FIGHT loads the autosave from just before it,
    /// with the dice seed bumped so it doesn't go the same way. After two losses it uses RETRY ON STORY
    /// where offered and logs it to stderr (so a party the fight is too hard for on Balanced still gets
    /// its pictures). The run continues in the loaded zone from the beat that was playing when the
    /// fight started.
    /// </summary>
    /// <exception cref="InvalidOperationException">If the run lost more fights than allowed, which means a fight is too hard, not unlucky.</exception>
    private void FightAgain(GameOverScreen over)
    {
        if (++_proofLosses > ProofMostLosses)
            throw new InvalidOperationException($"The proof run has lost {_proofLosses} fights; one of them is too hard for the party, not just unlucky.");

        ExploreScreen.ProofSeed++;
        ExploreScreen.ProofResumeAt = ExploreScreen.ProofBeatsDone;
        if (RetryState.LossesIn(over.ProofFight) < ProofStoryAfter) over.ProofLoadLastSave();
        else if (over.ProofRetryOnStory()) Console.Error.WriteLine($"proof: {over.ProofFight} lost {RetryState.LossesIn(over.ProofFight)} times on Balanced; retried on Story.");
        _proofSubject = null;
        _proofWaitStart = _proofFrame;
    }

    /// <summary>The first screen of type T on the stack that isn't exiting (and passes the test, if given), or null.</summary>
    private T Find<T>(System.Func<T, bool> test = null) where T : GameScreen
    {
        foreach (GameScreen screen in _screenManager.GetScreens())
            if (screen is T found && !found.IsExiting && (test is null || test(found))) return found;
        return null;
    }

    /// <summary>Waits for a screen of type T to open, then runs one step of its schedule each frame until done.</summary>
    /// <typeparam name="T">The screen to wait for.</typeparam>
    /// <param name="step">One frame of its schedule. Returns the file name to save, or null.</param>
    /// <param name="end">The last frame of its schedule.</param>
    /// <param name="next">Which part comes next.</param>
    /// <param name="test">Which screen of type T it must be, or null for any. Zones use this because the last zone's screen is still fading out when the next one's stage starts.</param>
    private string RunSubject<T>(System.Func<T, string> step, int end, ProofStage next, System.Func<T, bool> test) where T : GameScreen
    {
        if (_proofSubject is not T subject)
        {
            T found = Find(test);
            if (found is not null)
            {
                _proofSubject = found;
                _proofSubjectStart = _proofFrame;
            }
            else if (_proofFrame - _proofWaitStart > ProofLostFrames)
            {
                // Throws on purpose: if a part's screen never opens, the previous part didn't end where it should,
                // and waiting longer would just hang the run with no message.
                throw new InvalidOperationException($"The proof run waited {ProofLostFrames} frames for {_proofStage}'s screen, and it never opened.");
            }
            return null;
        }

        if (Frame() > end || subject.IsExiting)
        {
            _proofStage = next;
            _proofSubject = null;
            _proofWaitStart = _proofFrame;
            return null;
        }

        return step(subject);
    }

    /// <summary>How many frames the current screen has been open.</summary>
    private int Frame() => _proofFrame - _proofSubjectStart;

    /// <summary>Copies new sounds from the audio manager's log, with the frame they played on.</summary>
    private void RecordProofAudio()
    {
        for (; _proofAudioSeen < _audio.Log.Count; _proofAudioSeen++)
            _proofAudio.Append(_proofFrame).Append(' ').AppendLine(_audio.Log[_proofAudioSeen]);
    }

    /// <summary>Saves the canvas if a picture is pending. It's always canvas size, whatever size the window is.</summary>
    private void EndProofCapture()
    {
        _proofDrawn = true;
        if (_proofPending is null) return;

        GraphicsDevice.SetRenderTarget(null);

        string path = Path.Combine(ProofDirectory, _proofPending);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (FileStream file = File.Create(path))
            _canvas.Target.SaveAsPng(file, ScreenWidth, ScreenHeight);

        _proofPending = null;
    }
}
