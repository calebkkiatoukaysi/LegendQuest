using System;
using System.IO;
using System.Linq;
using LegendQuest.Components;
using LegendQuest.StateManagement;
using LegendQuest.Story;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest;

public partial class LegendQuestGame
{
    private PaintingGallery _paintingGallery;

    private string ProofPaintings()
    {
        if (_paintingGallery is null)
        {
            ClearScreens();
            _paintingGallery = new PaintingGallery();
            _screenManager.AddScreen(_paintingGallery);
            return null;
        }

        string shot = _paintingGallery.Step();
        if (_paintingGallery.Done) _proofStage = ProofStage.Done;
        return shot;
    }

    /// <summary>Captures the actual painting renderer, with effects at two different times.</summary>
    private sealed class PaintingGallery : GameScreen
    {
        private static readonly GameTime FrameTime = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));
        private readonly string[] _ids = Paintings.All.OrderBy(id => id, StringComparer.Ordinal).ToArray();
        private readonly PaintingSprite _painting = new();
        private ContentManager _content;
        private int _next, _frame;
        private string _shown;

        public bool Done => _next == _ids.Length;

        public override void Activate()
        {
            _content = new ContentManager(ScreenManager.Game.Services, "Content");
            _painting.LoadContent(_content, _ids);
        }

        public string Step()
        {
            if (Done) return null;
            _shown = _ids[_next];
            _painting.Update(FrameTime);

            if (++_frame == 3) return Path.Combine("paintings", _shown + "-early.png");
            if (_frame < 57) return null;

            _frame = 0;
            _next++;
            return Path.Combine("paintings", _shown + "-late.png");
        }

        public override void Draw(GameTime gameTime)
        {
            if (_shown is null) return;
            SpriteBatch batch = ScreenManager.SpriteBatch;
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            _painting.Draw(batch, _shown, 1f);
            batch.End();
        }

        public override void Unload()
        {
            _painting.Unload();
            _content?.Dispose();
        }
    }
}
