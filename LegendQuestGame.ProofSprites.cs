using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.StateManagement;

namespace LegendQuest;

/// <summary>
/// Sprites part of the proof run (--proof dir Sprites): contact sheets of the cast in both art
/// styles, so the pixel art can be compared by eye with the painting it came from.
/// </summary>
/// <remarks>
/// Starts right away like the Moves part and only builds the figures on the sheets.
/// pixel/lineup.png is the main cast at room size: painted standing, then pixel standing, walking
/// and striking. pixel/(id).png is one character at 4x: painted and pixel side by side, then the
/// pixel figure walking, jogging, ready, winding up, striking, hurt and down. Each figure is posed
/// by its real clip (a WalkerSprite stepped to the time), so the sheet shows what the game draws.
/// pixel/creature-(id)-(n).png is a painted creature at room size: its ten sheet frames facing
/// right, then left.
/// </remarks>
public partial class LegendQuestGame
{
    /// <summary>The screen the Sprites part captures.</summary>
    private SpritesProof _spritesProof;

    /// <summary>One frame of the Sprites part: opens its screen the first time, then returns each sheet to save until done.</summary>
    private string ProofSprites()
    {
        if (_spritesProof is null)
        {
            foreach (GameScreen screen in _screenManager.GetScreens()) _screenManager.RemoveScreen(screen);
            _spritesProof = new SpritesProof();
            _screenManager.AddScreen(_spritesProof);
            return null;
        }
        string shot = _spritesProof.Step();
        if (_spritesProof.Done) _proofStage = ProofStage.Done;
        return shot is null ? null : Path.Combine("pixel", shot);
    }

    /// <summary>The sheets, one every few frames, each a grid of figures posed by their clips.</summary>
    private sealed class SpritesProof : GameScreen
    {
        /// <summary>Who's on the sheets: both player bases, the Soul-Bound, the companions, the opening cast, two foes and three townsfolk.</summary>
        private static readonly string[] Cast =
        {
            "you-male", "you-female", "soulbound", "brannock", "sera", "mira", "kael", "corra", "tomas", "grell",
            "hollowed-footman", "bandit", "smith", "flower-seller", "pip",
        };

        /// <summary>The second lineup: the City Watch and its captain, and the docks and Questeria townsfolk.</summary>
        private static readonly string[] Town =
        {
            "watch", "hale", "brisk", "lookout", "odelle", "red-gull", "fennick", "hedda", "refugee-child", "netty", "maud", "osric", "lark", "ilsa", "wren",
        };

        /// <summary>The creatures cut from ChatGPT's frames, and what their ten sheet frames are.</summary>
        private static readonly string[] Beasts = { "sea-wraith", "gloomfang", "thornmother", "vault-construct" };
        private static readonly string[] BeastFrames = { "stand", "step 1", "step 2", "step 3", "step 4", "wind up", "strike", "cast", "hurt", "down" };

        /// <summary>Background behind the figures: a room's mid tone and a darker one, to judge outlines against.</summary>
        private static readonly Color Paper = new(132, 150, 128), PaperDark = new(84, 96, 104);

        /// <summary>Frames a sheet is shown before its picture is taken.</summary>
        private const int Settle = 3;

        /// <summary>One figure on a sheet: who, which style, which clip (null for standing), how far in, and feet position in world pixels. A creature has a sheet frame and a facing instead of a clip.</summary>
        private sealed record Cell(string Id, ArtLook Look, string Clip, float Time, Vector2 Feet, string Label, int Frame = -1, Direction Facing = Direction.Right)
        {
            public WalkerSprite Walker;
        }

        private readonly List<(string Name, int Zoom, List<Cell> Cells)> _sheets = new();
        private ContentManager _content;
        private SpriteFont _font;
        private Texture2D _pixel;
        private int _sheet = -1, _frame;

        /// <summary>Whether every sheet has been captured.</summary>
        public bool Done { get; private set; }

        public override void Activate()
        {
            _content = new ContentManager(ScreenManager.Game.Services, "Content");
            _font = _content.Load<SpriteFont>("spectral-ui");
            _pixel = new Texture2D(ScreenManager.GraphicsDevice, 1, 1);
            _pixel.SetData(new[] { Color.White });
            Plan();
            string only = Environment.GetEnvironmentVariable("LQ_SPRITES_ONLY");
            if (!string.IsNullOrEmpty(only)) _sheets.RemoveAll(sheet => !sheet.Name.Contains(only, StringComparison.Ordinal));
        }

        public override void Unload()
        {
            _pixel?.Dispose();
            _content?.Unload();
        }

        /// <summary>Lays out the sheets.</summary>
        private void Plan()
        {
            // The lineup, at room size.
            const int zoom = 4;
            var lineup = new List<Cell>();
            float column = ScreenWidth / (float)Cast.Length / zoom, row = ScreenHeight / 4f / zoom;
            for (int i = 0; i < Cast.Length; i++)
            {
                float x = (i + 0.45f) * column;
                lineup.Add(new Cell(Cast[i], ArtLook.Painted, null, 0.5f, new Vector2(x, row - 3f), null));
                lineup.Add(new Cell(Cast[i], ArtLook.Pixel, null, 0.5f, new Vector2(x, row * 2f - 3f), null));
                lineup.Add(new Cell(Cast[i], ArtLook.Pixel, "walk", 0.35f, new Vector2(x, row * 3f - 3f), null));
                lineup.Add(new Cell(Cast[i], ArtLook.Pixel, "auto", 0.2f, new Vector2(x, row * 4f - 3f), null));
            }
            _sheets.Add(("lineup", zoom, lineup));

            // The Watch and the townsfolk, same layout.
            var town = new List<Cell>();
            column = ScreenWidth / (float)Town.Length / zoom;
            for (int i = 0; i < Town.Length; i++)
            {
                float x = (i + 0.45f) * column;
                town.Add(new Cell(Town[i], ArtLook.Painted, null, 0.5f, new Vector2(x, row - 3f), null));
                town.Add(new Cell(Town[i], ArtLook.Pixel, null, 0.5f, new Vector2(x, row * 2f - 3f), null));
                town.Add(new Cell(Town[i], ArtLook.Pixel, "walk", 0.35f, new Vector2(x, row * 3f - 3f), null));
                town.Add(new Cell(Town[i], ArtLook.Pixel, "auto", 0.2f, new Vector2(x, row * 4f - 3f), null));
            }
            _sheets.Add(("town", zoom, town));

            // Each character close up.
            foreach (string id in new[] { "watch", "hale" }.Concat(Cast))
            {
                const int close = 8;
                float wide = ScreenWidth / 5f / close, tall = (ScreenHeight - 20f) / 2f / close;
                (ArtLook Look, string Clip, float Time, string Label)[] poses =
                {
                    (ArtLook.Painted, null, 0.5f, "painted"), (ArtLook.Pixel, null, 0.5f, "pixel"), (ArtLook.Pixel, "walk", 0.25f, "walk"),
                    (ArtLook.Pixel, "walk", 0.6f, "walk"), (ArtLook.Pixel, "jog", 0.3f, "jog"),
                    (ArtLook.Pixel, "ready", 0.5f, "ready"), (ArtLook.Pixel, "auto", 0.1f, "wind up"), (ArtLook.Pixel, "auto", 0.2f, "strike"),
                    (ArtLook.Pixel, "hurt", 0.12f, "hurt"), (ArtLook.Pixel, "die", 2f, "down"),
                };
                var cells = new List<Cell>();
                for (int i = 0; i < poses.Length; i++)
                {
                    var feet = new Vector2((i % 5 + (i == 9 ? 0.6f : i == 8 ? 0.3f : 0.45f)) * wide, (i / 5 + 1) * tall - 3f);
                    cells.Add(new Cell(id, poses[i].Look, poses[i].Clip, poses[i].Time, feet, poses[i].Label));
                }
                _sheets.Add((id, close, cells));
            }

            // The painted creatures at room size: every sheet frame facing right, then left.
            foreach (string id in Beasts)
            {
                Point frame = Creatures.Get(id).Shape.Frame;
                int across = Math.Min(5, ScreenWidth / zoom / frame.X), down = ScreenHeight / zoom / frame.Y;
                float wide = ScreenWidth / (float)zoom / across, tall = ScreenHeight / (float)zoom / down;
                for (int i = 0; i < 2 * BeastFrames.Length; i++)
                {
                    int place = i % (across * down);
                    if (place == 0) _sheets.Add(($"creature-{id}-{i / (across * down) + 1}", zoom, new List<Cell>()));
                    var feet = new Vector2(MathF.Round((place % across + 0.5f) * wide), MathF.Round((place / across + 1) * tall) - 6f);
                    bool right = i < BeastFrames.Length;
                    _sheets[^1].Cells.Add(new Cell(id, ArtLook.Pixel, null, 0f, feet, BeastFrames[i % BeastFrames.Length], i % BeastFrames.Length, right ? Direction.Right : Direction.Left));
                }
            }
        }

        /// <summary>Advances a frame, and returns the sheet name to save once it's settled.</summary>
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

        /// <summary>Builds a cell's figure and steps its clip to the cell's time.</summary>
        private void Pose(Cell cell)
        {
            if (cell.Frame >= 0)
            {
                cell.Walker = Beast(cell);
                return;
            }
            var walker = new WalkerSprite { Art = ImportedArt.Get(cell.Id), Facing = Direction.Right, Position = cell.Feet };
            walker.LoadContent(_content);
            cell.Walker = walker;
            if (cell.Clip is string clip)
            {
                walker.InFight = clip != "walk" && clip != "jog";
                if (clip == "auto") clip = "auto-" + walker.Weapon + "-1";
                if (walker.PlayMove(clip, hold: true) is null) walker.PlayMove("auto-one-hand-1", hold: true);
            }
            for (int i = 0; i < (int)MathF.Round(cell.Time * 60f) + 1; i++) walker.Update(1f / 60f);
        }

        /// <summary>A creature drawn from its sheet, showing one frame: standing, a step, or a fighting pose.</summary>
        private WalkerSprite Beast(Cell cell)
        {
            Creature creature = Creatures.Get(cell.Id);
            var walker = new WalkerSprite { Shape = creature.Shape, Sheet = _content.Load<Texture2D>(creature.Texture), Facing = cell.Facing, Position = cell.Feet };
            walker.LoadContent(_content);
            if (cell.Frame > 4) walker.Play((WalkerPose)(cell.Frame - 4));
            else if (cell.Frame > 0)
            {
                // A step lasts 0.14 s (WalkerSprite.StepTime). Stops in the middle of this one.
                walker.IsWalking = true;
                walker.Update(0.14f * (cell.Frame - 0.5f));
            }
            return walker;
        }

        public override void Draw(GameTime gameTime)
        {
            if (_sheet < 0 || _sheet >= _sheets.Count) return;
            (string name, int zoom, List<Cell> cells) = _sheets[_sheet];
            SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
            ArtLook was = ArtSettings.Look;

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            spriteBatch.Draw(_pixel, new Rectangle(0, 0, ScreenWidth, ScreenHeight), Paper);
            spriteBatch.Draw(_pixel, new Rectangle(ScreenWidth * 4 / 5, 0, ScreenWidth / 5, ScreenHeight), PaperDark);
            spriteBatch.End();

            foreach (ArtLook look in new[] { ArtLook.Painted, ArtLook.Pixel })
            {
                ArtSettings.Look = look;
                spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: Matrix.CreateScale(zoom, zoom, 1f));
                foreach (Cell cell in cells)
                    if (cell.Look == look) cell.Walker?.Draw(spriteBatch, 0.5f, 1f / zoom, Color.White);
                spriteBatch.End();
            }
            ArtSettings.Look = was;

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
            foreach (Cell cell in cells)
                if (cell.Label is not null)
                    Text.Draw(spriteBatch, _font, cell.Label.ToUpperInvariant(), cell.Feet.X * zoom, cell.Feet.Y * zoom + 4f, Palette.Bone, Palette.Shadow, centred: true, width: 110f);
            Text.Draw(spriteBatch, _font, name.ToUpperInvariant(), 12f, 8f, Palette.Bone, Palette.Shadow);
            spriteBatch.End();
        }
    }
}
