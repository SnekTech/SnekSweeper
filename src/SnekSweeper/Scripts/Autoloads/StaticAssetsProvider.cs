using SnekSweeper.CustomResources;

namespace SnekSweeper.Autoloads;

public partial class StaticAssetsProvider : Node
{
    [Export]
    public AnimatedGlyphSet MouseAnimatedGlyphs { get; set; } = null!;
}
