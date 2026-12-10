using SnekGameDevKit.ScrollMenu;

namespace BasicTests.ScrollMenuTests;

class MockScrollMenuItem : IScrollMenuItem;

static class MockScrollMenuItemExtensions
{
    extension(MockScrollMenuItem)
    {
        internal static IScrollMenuItem[] CreateArray(int count) =>
            [.. Enumerable.Range(0, count).Select(_ => new MockScrollMenuItem())];
    }
}
