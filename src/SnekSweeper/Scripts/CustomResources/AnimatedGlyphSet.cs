namespace SnekSweeper.CustomResources;

[GlobalClass]
public partial class AnimatedGlyphSet : Resource
{
    [Export]
    public PackedScene MouseWheel { get; set; } = null!;

    [Export]
    public PackedScene MouseLeftClick { get; set; } = null!;

    [Export]
    public PackedScene MouseRightClick { get; set; } = null!;
}
