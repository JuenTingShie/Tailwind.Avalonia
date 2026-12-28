using Avalonia.Controls;
using Avalonia.Input;

namespace TailwindCSS.Avalonia.PlatformTests.Interactivity;

// The headless platform (and its cursor factory) is provided by HeadlessPlatformFixture; the tests that create a
// Cursor run on its UI thread, where the platform services are available.
public class TwCursorTests
{
    [Theory]
    [InlineData("cursor-auto")]
    [InlineData("cursor-default")]
    [InlineData("cursor-pointer")]
    [InlineData("cursor-text")]
    [InlineData("cursor-wait")]
    [InlineData("cursor-progress")]
    [InlineData("cursor-crosshair")]
    [InlineData("cursor-move")]
    [InlineData("cursor-help")]
    [InlineData("cursor-not-allowed")]
    [InlineData("cursor-none")]
    [InlineData("cursor-ew-resize")]
    [InlineData("cursor-ns-resize")]
    [InlineData("cursor-grab")]
    [InlineData("cursor-grabbing")]
    [InlineData("cursor-zoom-in")]
    [InlineData("cursor-zoom-out")]
    [InlineData("cursor-context-menu")]
    [InlineData("cursor-cell")]
    [InlineData("cursor-vertical-text")]
    public void SetClass_Applies_Cursor_When_Platform_Provides_Factory(string className)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, className);

            Assert.NotNull(border.Cursor);
        });
    }

    [Theory]
    [InlineData("cursor-copy", StandardCursorType.DragCopy)]
    [InlineData("cursor-alias", StandardCursorType.DragLink)]
    [InlineData("cursor-no-drop", StandardCursorType.No)]
    [InlineData("cursor-all-scroll", StandardCursorType.SizeAll)]
    [InlineData("cursor-col-resize", StandardCursorType.SizeWestEast)]
    [InlineData("cursor-row-resize", StandardCursorType.SizeNorthSouth)]
    [InlineData("cursor-n-resize", StandardCursorType.TopSide)]
    [InlineData("cursor-e-resize", StandardCursorType.RightSide)]
    [InlineData("cursor-s-resize", StandardCursorType.BottomSide)]
    [InlineData("cursor-w-resize", StandardCursorType.LeftSide)]
    [InlineData("cursor-ne-resize", StandardCursorType.TopRightCorner)]
    [InlineData("cursor-nw-resize", StandardCursorType.TopLeftCorner)]
    [InlineData("cursor-se-resize", StandardCursorType.BottomRightCorner)]
    [InlineData("cursor-sw-resize", StandardCursorType.BottomLeftCorner)]
    [InlineData("cursor-nesw-resize", StandardCursorType.TopRightCorner)]
    [InlineData("cursor-nwse-resize", StandardCursorType.TopLeftCorner)]
    public void SetClass_Uses_The_Closest_Standard_Cursor(string className, StandardCursorType expected)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, className);

            Assert.Equal(new Cursor(expected).ToString(), border.Cursor?.ToString());
        });
    }

    [Fact]
    public void SetClass_Clears_Cursor_When_Class_Removed()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "cursor-pointer");
            Tw.SetClass(border, null);

            Assert.Null(border.Cursor);
        });
    }

    [Fact]
    public void SetClass_Ignores_Unknown_Cursor()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "cursor-banana");

            Assert.Null(border.Cursor);
        });
    }
}
