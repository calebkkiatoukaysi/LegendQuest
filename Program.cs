using System;
using LegendQuest;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;

// Dev switches:
// --simulate <encounter-id> [runs] [story|balanced|tactician] runs a fight headless with AI on both
//   sides, prints the results against its targets and exits 1 if anything failed. No window opens.
//   "all" runs every fight, "classes" tries each class as you, "selftest" checks the engine,
//   trace:<encounter-id> prints one run, skill:<skill-id> runs one skill's scripted fight.
//   Default difficulty is Balanced. Tactician results are for information only.
// --proof <dir> [part] plays through the screens, saves a picture of each into <dir> and quits.
//   With a part (a ProofStage, like Docks) it stops after that part.
// --validate checks every zone, conversation, shop, loot table and imported character picture the
//   same way the game does at startup, prints problems, and exits 1 if there are any.
// Anything else starts the game.
if (args.Length > 1 && args[0] == "--simulate")
{
    int runs = BattleSimulator.DefaultRuns;
    Difficulty difficulty = Difficulty.Balanced;
    for (int i = 2; i < args.Length; i++)
    {
        bool number = int.TryParse(args[i], out int count);
        if (number && count > 0) runs = count;
        else if (!number && Enum.TryParse(args[i], true, out Difficulty named) && Enum.IsDefined(named)) difficulty = named;
        else
        {
            Console.Error.WriteLine($"--simulate: \"{args[i]}\" is neither a number of runs nor story, balanced or tactician.");
            Environment.ExitCode = 1;
            return;
        }
    }
    if (!BattleSimulator.Run(args[1], runs, difficulty)) Environment.ExitCode = 1;
    return;
}

if (args.Length > 0 && args[0] == "--validate")
{
    try
    {
        LegendQuestGame.LoadAndCheckData();
    }
    catch (Exception fault)
    {
        Console.Error.WriteLine(fault.Message);
        Environment.Exit(1);
    }
    // Gear art that isn't painted yet is a note. Broken gear data fails.
    LegendQuest.Characters.PeopleArt.ReadManifest(System.IO.Path.Combine(AppContext.BaseDirectory, "Content", LegendQuest.Characters.PeopleArt.Folder, "people.json"));
    var (gearNotes, gearProblems) = LegendQuest.Characters.GearReport.Check();
    foreach (string note in gearNotes) Console.WriteLine("validate: note: " + note);
    if (gearProblems.Count > 0)
    {
        foreach (string problem in gearProblems) Console.Error.WriteLine(problem);
        Environment.Exit(1);
    }
    foreach (string clip in MotionTimings.Missing(SkillCatalog.Clips()))
        Console.WriteLine($"validate: warning: clips.json has no clip {clip}; the engine times it by its fallback.");
    Console.WriteLine("validate: every zone, conversation, shop, loot table, imported picture and character part checks out.");
    return;
}

// --tour <dir> is the proof run for character creation only. It clicks through every face, hair,
// swatch and extra and saves a picture of each.
bool tour = args.Length > 1 && args[0] == "--tour";
bool proof = tour || args.Length > 1 && args[0] == "--proof";
using var game = new LegendQuestGame
{
    ProofDirectory = proof ? args[1] : null,
    ProofLast = tour ? ProofStage.Creation : proof && args.Length > 2 && Enum.TryParse(args[2], out ProofStage last) ? last : ProofStage.Done,
    ProofTour = tour,
};
game.Run();
