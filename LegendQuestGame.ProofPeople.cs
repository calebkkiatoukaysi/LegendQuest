using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Components;
using LegendQuest.Items;
using LegendQuest.StateManagement;

namespace LegendQuest;

/// <summary>
/// People part of the proof run (--proof dir People). Draws the PeopleArt sprites the way the game
/// does so converted sheets can be checked by eye. Each sheet is a grid of walkers, each stepped to
/// a time in a clip and labeled. Shows Sera in every clip and facing left, the heroes (both bases,
/// a Stoneborn and a Hearthling, recolored, with hair), a townsperson (Tomas), and the player's
/// portraits in every expression with the HUD bust.
/// Anyone without a sheet is drawn from parts, so without ChatGPT's sheets this shows the old figures.
/// </summary>
public partial class LegendQuestGame
{
    private PeopleProof _peopleProof;

    private string ProofPeople()
    {
        if (_peopleProof is null)
        {
            foreach (GameScreen screen in _screenManager.GetScreens()) _screenManager.RemoveScreen(screen);
            _peopleProof = new PeopleProof();
            _screenManager.AddScreen(_peopleProof);
            return null;
        }
        string shot = _peopleProof.Step();
        if (_peopleProof.Done) _proofStage = ProofStage.Done;
        return shot is null ? null : Path.Combine("people", shot);
    }

    private sealed class PeopleProof : GameScreen
    {
        private const int Settle = 3, Zoom = 4;
        private static readonly Color Paper = new(132, 150, 128);

        private sealed record Cell(Func<WalkerSprite> Make, string Clip, float Time, bool Left, string Label, Vector2 Feet)
        {
            public WalkerSprite Walker;
        }

        private readonly List<(string Name, List<Cell> Cells, List<PartyMember> Portraits)> _sheets = new();
        private ContentManager _content;
        private SpriteFont _font;
        private Texture2D _pixel;
        private int _sheet = -1, _frame;

        public bool Done { get; private set; }

        public override void Activate()
        {
            _content = new ContentManager(ScreenManager.Game.Services, "Content");
            _font = _content.Load<SpriteFont>("spectral-ui");
            _pixel = new Texture2D(ScreenManager.GraphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });
            Plan();
        }

        public override void Unload()
        {
            _pixel?.Dispose();
            _content?.Unload();
        }

        private static PartyMember Hero(string id, ClassId cls, Ancestry ancestry, string face, string hair, int skin, int hairTint, int eyes, string beard = null)
        {
            PartyMember member = Origins.Create(id);
            member.Class = cls;
            member.Look.Ancestry = ancestry;
            member.Look.Portrait = face;
            member.Look.HairPart = hair;
            member.Look.SkinTint = skin;
            member.Look.HairTint = hairTint;
            member.Look.EyeTint = eyes;
            if (beard is not null) member.Look.Extras = new Dictionary<string, string> { ["beard"] = beard };
            return member;
        }

        private static readonly (string Clip, float Time, string Label)[] Fight =
        {
            (null, 0.4f, "idle"), (null, 2.1f, "idle later"), ("walk", 0.05f, "walk 0"), ("walk", 0.3f, "walk 1"), ("walk", 0.6f, "walk 2"),
            ("walk", 0.85f, "walk 3"), ("jog", 0.02f, "jog step"), ("jog", 0.2f, "jog pass"), ("talk", 0.4f, "talk"), ("ready-one-hand", 0.3f, "ready"),
            ("auto-one-hand-1", 0.1f, "auto before hit"), ("auto-one-hand-1", 0.3f, "auto after hit"), ("skill-wizard-fire-bolt", 0.4f, "cast skill"),
            ("block", 0.2f, "block"), ("hurt", 0.15f, "hurt"), ("die", 1.1f, "die"), ("victory-one-hand", 0.6f, "victory"), (null, 0.4f, "facing left"),
        };

        private void Plan()
        {
            float column = ScreenWidth / 9f / Zoom, row = ScreenHeight / 2f / Zoom;
            List<Cell> Grid(Func<WalkerSprite> make)
            {
                var cells = new List<Cell>();
                for (int i = 0; i < Fight.Length; i++)
                    cells.Add(new Cell(make, Fight[i].Clip, Fight[i].Time, Fight[i].Label == "facing left", Fight[i].Label,
                        new Vector2((i % 9 + 0.5f) * column, (i / 9 + 1) * row - 12f)));
                return cells;
            }

            string[] paintedClasses =
            {
                "fighter", "ashwalker", "wayfarer", "gilded-knight", "hemomancer",
                "hivekeeper", "glasswright", "lamplighter", "crownsworn", "hourwarden",
            };
            foreach (string classId in paintedClasses)
            foreach (string body in new[] { "female", "male" })
            {
                string sheet = $"hero-{classId}-{body}";
                if (PeopleArt.Resolve(sheet) is null) continue;

                string weapon = classId switch
                {
                    "ashwalker" => "two-hand",
                    "wayfarer" or "hourwarden" => "staff",
                    "hemomancer" => "unarmed",
                    _ => "one-hand",
                };
                _sheets.Add((sheet + "-painted", Grid(() => new WalkerSprite
                {
                    Art = PeopleArt.Tagged(ImportedArt.Get("sera"), sheet),
                    WeaponKind = weapon,
                }), null));
            }

            _sheets.Add(("sera", Grid(() => new WalkerSprite { Art = ImportedArt.Get("sera"), WeaponKind = "bow" }), null));

            PartyMember man = Hero(Origins.You, ClassId.Fighter, Ancestry.Human, "face-m03", "hair-03", 3, 2, 3, "beard-08");
            PartyMember woman = Hero(Origins.SoulBound, ClassId.Fighter, Ancestry.Sylvan, "face-f03", "hair-27", 8, 11, 8);
            PartyMember stone = Hero(Origins.You, ClassId.Fighter, Ancestry.Stoneborn, "face-m05", "hair-01", 11, 5, 4);
            PartyMember hearth = Hero(Origins.SoulBound, ClassId.Fighter, Ancestry.Hearthling, "face-f04", "hair-22", 5, 7, 2);
            _sheets.Add(("hero-male", Grid(() => new WalkerSprite { Art = ImportedArt.For(man), WeaponKind = "one-hand" }), null));
            _sheets.Add(("hero-female", Grid(() => new WalkerSprite { Art = ImportedArt.For(woman), WeaponKind = "one-hand" }), null));

            // The four heroes side by side, standing and striking, to compare heights and colors.
            var line = new List<Cell>();
            PartyMember[] heroes = { man, woman, stone, hearth };
            string[] names = { "human man", "sylvan woman", "stoneborn", "hearthling" };
            for (int i = 0; i < heroes.Length; i++)
            {
                PartyMember who = heroes[i];
                line.Add(new Cell(() => new WalkerSprite { Art = ImportedArt.For(who) }, null, 0.4f, false, names[i], new Vector2((i * 2 + 0.6f) * column, row - 12f)));
                line.Add(new Cell(() => new WalkerSprite { Art = ImportedArt.For(who) }, "auto-one-hand-1", 0.3f, false, "strike", new Vector2((i * 2 + 1.4f) * column, row - 12f)));
                line.Add(new Cell(() => new WalkerSprite { Art = ImportedArt.For(who) }, "die", 1.1f, false, "down", new Vector2((i * 2 + 0.8f) * column, row * 2 - 12f)));
            }
            _sheets.Add(("heroes", line, new List<PartyMember>(heroes)));

            var archers = new List<Cell>();
            foreach (bool female in new[] { true, false })
            {
                foreach (int skin in new[] { 0, 11 })
                {
                    PartyMember who = Hero(female ? Origins.SoulBound : Origins.You, ClassId.LodgeRanger, Ancestry.Human,
                        female ? "face-f03" : "face-m03", "hair-03", skin, 2, 3);
                    who.Equip("padded-armour", EquipmentSlot.Body);
                    who.Equip("longbow", EquipmentSlot.MainHand);
                    foreach (var shot in new[] { (0.1f, "draw"), (0.3f, "full draw"), (0.4f, "loose") })
                    {
                        int archerIndex = archers.Count;
                        Vector2 feet = new((archerIndex % 6 + 0.5f) * ScreenWidth / (6f * Zoom), (archerIndex / 6 + 1) * row - 12f);
                        archers.Add(new Cell(() => new WalkerSprite { Art = ImportedArt.For(who), WeaponKind = "bow" },
                            "auto-bow-1", shot.Item1, false, shot.Item2, feet));
                    }
                }
            }
            _sheets.Add(("padded-archers", archers, null));

            // Gear: each painted look (or leather when none is) with a sword and shield, a greatsword
            // and a bow, then a helmet, a Stoneborn and a Hearthling, through the fight frames.
            var gear = new List<Cell>();
            var looks = new List<string>(PeopleArt.Looks.Keys);
            looks.Sort(StringComparer.Ordinal);
            if (looks.Count == 0) looks.Add("leather-male");
            if (Environment.GetEnvironmentVariable("LQ_GEAR_LOOK") is string requestedLook)
            {
                if (!looks.Contains(requestedLook))
                    throw new ArgumentException($"Unknown proof gear look '{requestedLook}'.");
                looks = new List<string> { requestedLook };
            }
            (string Main, string Off, string Head, Ancestry Ancestry, string Kind, string Label)[] kits =
            {
                ("longsword", "wooden-shield", null, Ancestry.Human, "one-hand", "sword+shield"),
                ("greatsword", null, null, Ancestry.Human, "two-hand", "greatsword"),
                ("longbow", null, null, Ancestry.Human, "bow", "bow"),
                ("longsword", "steel-shield", "iron-helm", Ancestry.Human, "one-hand", "iron helm and steel shield"),
                ("greatsword", null, null, Ancestry.Stoneborn, "two-hand", "stoneborn"),
                ("spear", null, "leather-cap", Ancestry.Hearthling, "polearm", "hearthling"),
            };
            (string Clip, float Time, string Label)[] moves =
            {
                (null, 0.4f, "ready"), ("auto-one-hand-1", 0.1f, "wind-up"), ("auto-one-hand-1", 0.3f, "strike"), ("block", 0.2f, "block"),
            };
            (string Clip, float Time, string Label)[] shots =
            {
                ("auto-bow-1", 0.1f, "draw"), ("auto-bow-1", 0.3f, "full draw"), ("auto-bow-1", 0.4f, "loose"), ("skill-lodge-ranger-volley", 0.25f, "volley"),
            };
            float gearColumn = ScreenWidth / 12f / Zoom, gearRow = ScreenHeight / 3f / Zoom;
            int slot = 0;
            foreach (string look in looks.GetRange(0, Math.Min(looks.Count, 2)))
            {
                string onBase = look.EndsWith("-female", StringComparison.Ordinal) ? "female" : "male";
                string armour = Array.Find(new[] { "padded-armour", "leather-armour", "studded-leather", "hide-armour", "chain-shirt", "scale-mail", "chain-mail", "plate-armour", "mage-robes" },
                    id => HeroGear.LookOf(ItemCatalog.Get(id)) + "-" + onBase == look) ?? "leather-armour";
                foreach (var kit in kits)
                {
                    PartyMember who = Hero(onBase == "female" ? Origins.SoulBound : Origins.You, ClassId.Fighter, kit.Ancestry, onBase == "female" ? "face-f03" : "face-m03", "hair-03", 3, 2, 3);
                    who.Equip(armour, EquipmentSlot.Body);
                    who.Equip(kit.Main, EquipmentSlot.MainHand);
                    if (kit.Off is not null) who.Equip(kit.Off, EquipmentSlot.OffHand);
                    if (kit.Head is not null) who.Equip(kit.Head, EquipmentSlot.Head);
                    foreach (var move in kit.Kind == "bow" ? shots : moves)
                    {
                        // One label per kit; the moves go ready, wind-up, strike, block (or draw, full draw, loose, volley).
                        string label = slot % 4 == 0 ? $"{look} {kit.Label}" : "";
                        string clip = move.Clip is "auto-one-hand-1" && kit.Kind != "one-hand" ? $"auto-{kit.Kind}-1" : move.Clip;
                        gear.Add(new Cell(() => new WalkerSprite { Art = ImportedArt.For(who), WeaponKind = kit.Kind }, clip, move.Time, false, label,
                            new Vector2((slot % 12 + 0.5f) * gearColumn, (slot / 12 + 1) * gearRow - 12f)));
                        slot++;
                    }
                }
            }
            _sheets.Add(("gear", gear, null));

            // The bare hand in the third walking step and the raised bow pose should match the face.
            var hands = new List<Cell>();
            foreach (int tint in new[] { 0, 8 })
            {
                foreach (var pose in new[] { ("chain-mail", "cheer"), ("mage-robes", "walk"), ("mage-robes", "cheer"), ("mage-robes", "loose-bow") })
                {
                    bool walking = pose.Item2 == "walk";
                    PartyMember who = Hero(Origins.You, ClassId.Fighter, Ancestry.Human, "face-m03", "hair-03", tint, 2, 3);
                    who.Equip(pose.Item1, EquipmentSlot.Body);
                    who.Equip(walking ? "quarterstaff" : "longbow", EquipmentSlot.MainHand);
                    float x = (hands.Count % 4 + 0.5f) * ScreenWidth / (4f * Zoom);
                    float y = (hands.Count / 4 + 1) * row - 12f;
                    hands.Add(new Cell(() => new WalkerSprite { Art = ImportedArt.For(who), WeaponKind = walking ? "staff" : "bow" },
                        pose.Item2, walking ? 0.62f : 0.3f, false, $"{pose.Item1} {pose.Item2}", new Vector2(x, y)));
                }
            }
            _sheets.Add(("armour-hands", hands, null));

            // A townsperson: standing, blinking, talking, walking.
            var town = new List<Cell>();
            (string Clip, float Time, string Label)[] standing = { (null, 1f, "stand"), (null, 0.05f, "blink?"), ("talk", 0.4f, "talk"), ("walk", 0.1f, "step"), ("walk", 0.4f, "step 2"), (null, 0.5f, "facing left") };
            for (int i = 0; i < standing.Length; i++)
                town.Add(new Cell(() => new WalkerSprite { Art = ImportedArt.Get("tomas") }, standing[i].Clip, standing[i].Time, standing[i].Label == "facing left", standing[i].Label,
                    new Vector2((i + 0.5f) * column, row - 12f)));
            _sheets.Add(("tomas", town, null));
        }

        public string Step()
        {
            if (Done) return null;
            if (_sheet < 0 || _frame > Settle)
            {
                _sheet++;
                _frame = 0;
                if (_sheet >= _sheets.Count)
                {
                    Done = true;
                    return null;
                }
                foreach (Cell cell in _sheets[_sheet].Cells) Pose(cell);
            }
            _frame++;
            return _frame == Settle ? _sheets[_sheet].Name + ".png" : null;
        }

        private void Pose(Cell cell)
        {
            WalkerSprite walker = cell.Make();
            walker.Facing = Direction.Right;
            walker.Position = cell.Feet;
            walker.LoadContent(_content);
            cell.Walker = walker;
            if (cell.Left) walker.Facing = Direction.Left;
            bool walking = cell.Clip is "walk" or "jog";
            if (cell.Clip is string clip)
            {
                walker.InFight = !walking && clip != "talk";
                // Townspeople step while walking. Everyone else plays the clip.
                if (walking && walker.People is { Standing: true }) walker.IsWalking = true;
                else if (walker.PlayMove(clip, hold: true) is null) walker.PlayMove("auto-one-hand-1", hold: true);
            }
            for (int i = 0; i < (int)MathF.Round(cell.Time * 60f) + 1; i++) walker.Update(1f / 60f);
            if (cell.Left) walker.Update(1f);
        }

        public override void Draw(GameTime gameTime)
        {
            if (_sheet < 0 || _sheet >= _sheets.Count) return;
            (string name, List<Cell> cells, List<PartyMember> portraits) = _sheets[_sheet];
            SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, ScreenHeight), Paper);
            spriteBatch.End();

            spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: Matrix.CreateScale(Zoom, Zoom, 1f));
            foreach (Cell cell in cells) cell.Walker?.Draw(spriteBatch, 0.5f, 1f / Zoom, Color.White);
            spriteBatch.End();

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            if (portraits is not null)
            {
                // Each hero's portrait in every expression, plus the HUD bust.
                for (int p = 0; p < portraits.Count; p++)
                {
                    PartyMember who = portraits[p];
                    int y = ScreenHeight / 2 + 40 + p * 100, x = 820;
                    if (PlayerPortraits.For(who) is (Texture2D sheet, string[] rows))
                        for (int r = 0; r < rows.Length; r++)
                            spriteBatch.Draw(sheet, new Rectangle(x + (r % 13) * 58, y, 56, 56), new Rectangle(0, r * 96, 96, 96), Color.White);
                    else Text.Draw(spriteBatch, _font, "NO COMPOSED PORTRAIT", x, y, Palette.Bone, Palette.Shadow);
                    if (ImportedArt.For(who) is ImportedFigure art)
                    {
                        spriteBatch.Draw(art.Portrait(new Point(64, 64)), new Rectangle(x - 80, y - 4, 64, 64), Color.White);
                    }
                }
            }
            spriteBatch.End();

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
            foreach (Cell cell in cells)
                Text.Draw(spriteBatch, _font, cell.Label.ToUpperInvariant(), cell.Feet.X * Zoom, cell.Feet.Y * Zoom + 4f, Palette.Bone, Palette.Shadow, centred: true, width: 160f);
            Text.Draw(spriteBatch, _font, "PEOPLE: " + name.ToUpperInvariant(), 12f, 8f, Palette.Bone, Palette.Shadow);
            spriteBatch.End();
        }
    }
}
