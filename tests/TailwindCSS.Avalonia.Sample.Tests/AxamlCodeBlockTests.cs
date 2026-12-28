using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia.Sample.Tests;

public class AxamlCodeBlockTests
{
    [Theory]
    [InlineData("<Border tw:Tw.Class=\"p-4 hover:bg-[#fff]\" />")]
    [InlineData("<TextBlock Text=\"{Binding Name}\" />")]
    [InlineData("<a:B C.D=\"\">\n    <!-- <E F=\"g\" /> -->\n    text\n</a:B>")]
    [InlineData("not markup")]
    [InlineData("")]
    public void The_Colored_Parts_Are_The_Whole_Code(string code) =>
        Assert.Equal(code, string.Concat(AxamlHighlighting.Tokenize(code).Select(token => token.Text)));

    [Fact]
    public void Classes_Markup_Extensions_And_Values_Have_Kinds_Of_Their_Own()
    {
        var tokens = AxamlHighlighting.Tokenize("<Border Tag=\"{Binding A, Converter={StaticResource B}}\" Width=\"4\" tw:Tw.Class=\"p-4\" />").ToList();

        Assert.Contains(("Border", AxamlTokenKind.Element), tokens);
        Assert.Contains(("Width", AxamlTokenKind.Attribute), tokens);
        Assert.Contains(("4", AxamlTokenKind.Value), tokens);
        Assert.Contains(("{Binding A, Converter={StaticResource B}}", AxamlTokenKind.MarkupExtension), tokens);
        Assert.Contains(("p-4", AxamlTokenKind.UtilityClass), tokens);
    }

    [Fact]
    public void Tab_Leaves_The_Code_And_The_Mouse_Selects_It()
    {
        SampleHeadless.Run(() =>
        {
            var code = new AxamlCodeBlock { Code = "<Border tw:Tw.Class=\"p-4\" />" };
            var after = new Button();
            var window = new Window { Width = 600, Height = 200, Content = new StackPanel { Children = { code, after } } };
            window.Show();

            try
            {
                var text = code.GetVisualDescendants().OfType<SelectableTextBlock>().Single();
                var start = text.TranslatePoint(new Point(1, 8), window)!.Value;
                window.MouseDown(start, MouseButton.Left);
                window.MouseMove(start.WithX(start.X + 1000), RawInputModifiers.LeftMouseButton);
                window.MouseUp(start.WithX(start.X + 1000), MouseButton.Left);

                Assert.True(text.IsFocused);
                Assert.Equal("<Border tw:Tw.Class=\"p-4\" />", text.SelectedText);

                window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
                Assert.True(code.CopyButton.IsFocused);
                window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
                Assert.True(after.IsFocused);
            }
            finally
            {
                window.Close();
            }
        });
    }
}
