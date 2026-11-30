using System;
using LegendQuest.Characters;
using LegendQuest.StateManagement;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest;

public partial class LegendQuestGame
{
    private CastGallery _castGallery;

    private string ProofCast()
    {
        if (_castGallery is null)
        {
            ClearScreens();
            _castGallery = new CastGallery();
            _screenManager.AddScreen(_castGallery);
            return null;
        }
        string shot = _castGallery.Step();
        if (_castGallery.Done) _proofStage = ProofStage.Done;
        return shot;
    }

    /// <summary>Review the actual runtime figures and portraits without story or combat prerequisites.</summary>
    private sealed class CastGallery : GameScreen
    {
        private static readonly string[] Names = { "valencia", "sera", "mira", "corra", "leon", "kael", "brannock" };
        private readonly WalkerSprite[] _figures = new WalkerSprite[Names.Length];
        private readonly Texture2D[] _portraits = new Texture2D[Names.Length];
        private ContentManager _content;
        private SpriteFont _font;
        private int _frame;
        public bool Done => _frame > 45;

        public override void Activate()
        {
            _content = new ContentManager(ScreenManager.Game.Services, "Content");
            _font = _content.Load<SpriteFont>("spectral-ui");
            for (int i = 0; i < Names.Length; i++)
            {
                ImportedFigure art = PartCatalog.Figure(Names[i])
                    ?? throw new InvalidOperationException($"Cast proof: missing runtime art for {Names[i]}.");
                if (!art.HasBody) throw new InvalidOperationException($"Cast proof: missing outfit for {Names[i]}.");
                _figures[i] = new WalkerSprite { Art = art, Position = new Vector2(32 + i * 55, 118), Facing = Direction.Right };
                _figures[i].LoadContent(_content);
                _portraits[i] = art.Portrait(new Point(156, 156));
            }
        }

        public string Step()
        {
            _frame++;
            if (_frame == 9)
                foreach (WalkerSprite walker in _figures) walker.PlayMove("jog", restart: true, hold: true);
            if (_frame == 35)
                foreach (WalkerSprite walker in _figures) walker.Facing = Direction.Left;
            foreach (WalkerSprite walker in _figures) walker.Update(1f / 60f);
            return _frame switch
            {
                4 => "cast/neutral.png",
                20 => "cast/walk-contact.png",
                31 => "cast/walk-passing.png",
                41 => "cast/walk-left.png",
                _ => null,
            };
        }

        public override void Draw(GameTime gameTime)
        {
            ScreenManager.GraphicsDevice.Clear(new Color(24, 23, 42));
            SpriteBatch batch = ScreenManager.SpriteBatch;
            batch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp,
                transformMatrix: Matrix.CreateScale(4f, 4f, 1f));
            foreach (WalkerSprite walker in _figures) walker.Draw(batch, .5f, .25f, Color.White);
            batch.End();
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            batch.DrawString(_font, "CAST ART - NEUTRAL FACES, MODULAR HAIR AND OUTFITS", new Vector2(32, 28), Color.Wheat);
            for (int i = 0; i < Names.Length; i++)
            {
                batch.DrawString(_font, Names[i].ToUpperInvariant(), new Vector2(48 + i * 220, 500), Color.White,
                    0f, Vector2.Zero, .65f, SpriteEffects.None, 0f);
                batch.Draw(_portraits[i], new Rectangle(48 + i * 220, 550, 156, 156), Color.White);
            }
            batch.End();
        }

        public override void Unload() => _content?.Unload();
    }
}
