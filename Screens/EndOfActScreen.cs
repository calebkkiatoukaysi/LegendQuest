using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Components;
using LegendQuest.Save;
using LegendQuest.StateManagement;
using LegendQuest.Story;

namespace LegendQuest.Screens;

/// <summary>
/// The end of what's built: shown once after the east gate scene. Sums up the run and lets you
/// keep playing (side quests, shops) or quit to the title.
/// </summary>
public class EndOfActScreen : MenuScreen
{
    private const string Heading = "TO BE CONTINUED";
    private const string Note = "THE CARAVAN IS LOADING FOR GREYWATCH. ACT 1 GOES ON IN CHAPTER 5.";
    private const string KeepLabel = "KEEP PLAYING";
    private const string TitleLabel = "QUIT TO TITLE";

    private const int PanelWidth = 860;
    private const float EntryGap = 16f;
    private const float HeadingGap = 26f;

    private static readonly TimeSpan FadeTime = TimeSpan.FromSeconds(0.8);

    private readonly FormPanel _panel = new();
    private readonly string[] _summary;

    private SpriteFont _font;
    private SpriteFont _detailFont;
    private Rectangle _panelBounds;
    private float _noteY;

    /// <summary>Builds the summary lines and the menu.</summary>
    /// <param name="game">The game that just finished the act.</param>
    public EndOfActScreen(SaveData game)
    {
        IsPopup = true;
        TransitionOnTime = FadeTime;
        TransitionOffTime = FadeTime;

        int quests = Quests.All.Count(q => Quests.Progress(q, game.Flags).State == QuestState.Done);
        TimeSpan played = TimeSpan.FromSeconds(game.PlaytimeSeconds);
        _summary = new[]
        {
            $"PARTY: {string.Join(", ", game.Party.Select(m => m.Name)).ToUpperInvariant()}",
            $"SIDE QUESTS DONE: {quests} OF {Quests.All.Count}",
            $"TIME PLAYED: {(int)played.TotalHours}H {played.Minutes:00}M",
        };

        var keep = new MenuEntry(KeepLabel, Palette.Torch);
        keep.Selected += ExitScreen;
        MenuEntries.Add(keep);

        var title = new MenuEntry(TitleLabel, Palette.Ember);
        title.Selected += () => LoadingScreen.Load(ScreenManager, null, new TitleBackgroundScreen(), new TitleScreen());
        MenuEntries.Add(title);
    }

    /// <summary>Loads the form and fonts, lays it out and plays the win jingle.</summary>
    public override void Activate()
    {
        base.Activate();
        _panel.LoadContent(Content, ScreenManager.GraphicsDevice);
        _font = Content.Load<SpriteFont>("spectral-ui");
        _detailFont = Content.Load<SpriteFont>("spectral-detail");
        LayOut();
        Audio.Play(Sfx.Victory);
    }

    /// <summary>Escape keeps playing.</summary>
    protected override void OnCancel() => ExitScreen();

    /// <summary>Draws the veil, the panel, the heading, the note and the summary, then the entries.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp);
        _panel.DrawVeil(spriteBatch, alpha);
        _panel.Draw(spriteBatch, _panelBounds, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        float x = _panelBounds.Center.X;
        Text.Draw(spriteBatch, _font, Heading, x, _panelBounds.Top + FormPanel.Padding,
            Palette.Gold * alpha, Palette.FormShadow * alpha, centred: true);
        Text.Draw(spriteBatch, _detailFont, Note, x, _noteY, Palette.Note * alpha, Palette.FormShadow * alpha, centred: true);
        float y = _noteY + _detailFont.LineSpacing + HeadingGap / 2f;
        foreach (string line in _summary)
        {
            Text.Draw(spriteBatch, _detailFont, line, x, y, Palette.Torch * alpha, Palette.FormShadow * alpha, centred: true);
            y += _detailFont.LineSpacing;
        }
        spriteBatch.End();

        base.Draw(gameTime);
    }

    /// <summary>Sizes the panel to fit everything and centres it.</summary>
    private void LayOut()
    {
        float entries = -EntryGap;
        foreach (MenuEntry entry in MenuEntries) entries += entry.Plate.Size.Y + EntryGap;

        float text = _font.LineSpacing + HeadingGap / 2f + _detailFont.LineSpacing
            + HeadingGap / 2f + _detailFont.LineSpacing * _summary.Length + HeadingGap;
        int height = (int)MathF.Round(FormPanel.Padding + text + entries + FormPanel.Padding);

        int width = (int)MathF.Max(PanelWidth, _detailFont.MeasureString(Note).X + FormPanel.Padding * 2);
        _panelBounds = new Rectangle(
            (LegendQuestGame.ScreenWidth - width) / 2,
            (LegendQuestGame.ScreenHeight - height) / 2,
            width,
            height);

        _noteY = _panelBounds.Top + FormPanel.Padding + _font.LineSpacing + HeadingGap / 2f;

        float top = _panelBounds.Top + FormPanel.Padding + text;
        LayOutColumn(new Vector2(_panelBounds.Center.X, top + entries / 2f), EntryGap);
    }
}
