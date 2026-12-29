namespace TwClass.Sample.Tests;

public class AxamlSnippetFormatterTests
{
    [Fact]
    public void One_Element_Is_Indented_By_Its_Depth() =>
        Assert.Equal("<Border>\n    <TextBlock />\n</Border>", AxamlSnippetFormatter.Format("<Border><TextBlock /></Border>"));

    [Theory]
    [InlineData("<Border />\n\n<TextBlock />")]
    [InlineData("<Window\n    xmlns:tw=\"using:TwClass\">\n</Window>")]
    [InlineData("npm ci\nnpm run package")]
    public void Other_Snippets_Stay_As_They_Were_Written(string snippet) =>
        Assert.Equal(snippet, AxamlSnippetFormatter.Format(snippet));
}
