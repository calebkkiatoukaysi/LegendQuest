namespace LegendQuest;

/// <summary>
/// Layer depths for SpriteBatch in BackToFront mode. 1 is the back, 0 is the front.
/// </summary>
/// <remarks>
/// Depth only sorts within one Begin/End. Additive things (torch light, title motes) need their own
/// batch, so batch order sorts first and these sort inside each batch.
/// </remarks>
public static class Layers
{
    /// <summary>The dimming veil behind a form. Back of the form's batch.</summary>
    public const float Veil = 0.60f;

    /// <summary>A form's panel, over the veil. Party cards use it too.</summary>
    public const float PanelPlate = 0.50f;

    /// <summary>The soft shadow under a panel: above the veil, below the panel.</summary>
    public const float PanelShadow = 0.55f;

    /// <summary>The torchlit border around the card of the character you control, and the fill behind a list row.</summary>
    public const float Selection = 0.45f;

    /// <summary>The marker on a picked list row, above its fill.</summary>
    public const float RowMarker = 0.40f;

    /// <summary>A portrait on a card, above the card.</summary>
    public const float Portrait = 0.30f;

    /// <summary>The empty part of a bar.</summary>
    public const float BarBack = 0.26f;

    /// <summary>The filled part of a bar, above the empty part.</summary>
    public const float BarFill = 0.25f;

    /// <summary>A button's plate.</summary>
    public const float ButtonPlate = 0.18f;

    /// <summary>The light from a button's groove, above its plate.</summary>
    public const float ButtonAccent = 0.17f;

    /// <summary>Something drawn on a button's face, like a row's arrows: above its light, under its label.</summary>
    public const float ButtonGlyph = 0.165f;

    /// <summary>Offset drop shadow behind a button's label.</summary>
    public const float ButtonLabelShadow = 0.16f;

    /// <summary>A button's label.</summary>
    public const float ButtonLabel = 0.15f;

    /// <summary>A soft smudge behind text so it's readable over anything.</summary>
    public const float TextBacking = 0.14f;

    /// <summary>Offset drop shadow just behind text.</summary>
    public const float TextShadow = 0.12f;

    /// <summary>Foreground text.</summary>
    public const float Text = 0.10f;

    // Maps are drawn in their own world-space batch, sorted by how far down the map things are.

    /// <summary>The ground layer of a map. Behind everything.</summary>
    public const float GroundTile = 1.00f;

    /// <summary>Edges where one kind of ground meets another, like a lawn's curb or the quay wall.</summary>
    public const float GroundEdge = 0.99f;

    /// <summary>The detail layer above the ground: fences, flowers, rubble.</summary>
    public const float DetailTile = 0.98f;

    /// <summary>Props lying flat on the ground, like Questeria's flower beds. Above tiles, below people.</summary>
    public const float GroundProp = 0.97f;

    /// <summary>Things on walls, like torches. Behind everyone on the floor.</summary>
    public const float WorldWall = 0.96f;

    /// <summary>A flame in a wall sconce. Above the sconce, still behind everyone on the floor.</summary>
    public const float WallFlame = 0.95f;

    /// <summary>Back and front of the range people and props are sorted into.</summary>
    private const float WorldFar = 0.90f;
    private const float WorldNear = 0.10f;

    /// <summary>Depth for something standing on the floor. The lower on the map, the further in front.</summary>
    /// <param name="footY">Y of its feet, in world pixels.</param>
    /// <param name="mapHeight">Map height in world pixels.</param>
    public static float OnFloor(float footY, float mapHeight) =>
        WorldFar - (WorldFar - WorldNear) * System.Math.Clamp(footY / mapHeight, 0f, 1f);
}
