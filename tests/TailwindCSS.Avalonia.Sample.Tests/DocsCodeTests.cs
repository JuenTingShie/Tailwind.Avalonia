using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using TailwindCSS.Avalonia.Sample.Docs;
using Path = Avalonia.Controls.Shapes.Path;

namespace TailwindCSS.Avalonia.Sample.Tests;

public class DocsCodeTests
{
    [Fact]
    public void Build_Prints_Listed_Attributes_Then_The_Class()
    {
        SampleHeadless.Run(() =>
        {
            var border = new Border { Width = 96, Height = 40 };
            Tw.SetClass(border, "bg-sky-500 min-h-[60px]");
            DocsCode.SetAttributes(border, "Width, Height");

            Assert.Equal("<Border Width=\"96\" Height=\"40\" tw:Tw.Class=\"bg-sky-500 min-h-[60px]\" />", DocsCode.Build(border));
        });
    }

    [Fact]
    public void Example_Appends_Generated_Snippets_Once_In_Document_Order()
    {
        SampleHeadless.Run(() =>
        {
            var first = new Border();
            var second = new Border();
            var repeat = new Border();
            Tw.SetClass(first, "p-4");
            Tw.SetClass(second, "p-8");
            Tw.SetClass(repeat, "p-4");
            DocsCode.SetShow(first, true);
            DocsCode.SetShow(second, true);
            DocsCode.SetShow(repeat, true);

            var example = new DocsExample { Code = "<Manual />", Content = new StackPanel { Children = { first, second, repeat } } };
            var window = new Window { Content = example };
            window.Show();

            Assert.Equal(["<Manual />", "<Border tw:Tw.Class=\"p-4\" />", "<Border tw:Tw.Class=\"p-8\" />"], example.Snippets);
        });
    }

    [Fact]
    public void ShowChildren_Nests_Direct_Children_That_Have_Classes()
    {
        SampleHeadless.Run(() =>
        {
            var inner = new Grid();
            Tw.SetClass(inner, "animate-spin");
            inner.Children.Add(new Border());
            var wrapper = new Border { Child = inner };
            Tw.SetClass(wrapper, "-scale-x-100");
            DocsCode.SetShowChildren(wrapper, true);

            Assert.Equal(
                "<Border tw:Tw.Class=\"-scale-x-100\">\n    <Grid tw:Tw.Class=\"animate-spin\" />\n</Border>",
                DocsCode.Build(wrapper));
        });
    }

    [Fact]
    public void Collect_Nests_A_Marked_Element_And_The_Panels_Between_Once()
    {
        SampleHeadless.Run(() =>
        {
            var inner = new TextBlock { Text = "Inside" };
            DocsCode.SetShow(inner, true);
            DocsCode.SetAttributes(inner, "Text");
            var panel = new StackPanel { Spacing = 8, Children = { new TextBlock { Text = "Not marked" }, inner } };
            DocsCode.SetAttributes(panel, "Spacing");
            var card = new Border { Child = panel };
            Tw.SetClass(card, "group");
            DocsCode.SetShow(card, true);

            Assert.Equal(
                ["<Border tw:Tw.Class=\"group\">\n    <StackPanel Spacing=\"8\">\n        <TextBlock Text=\"Inside\" />\n    </StackPanel>\n</Border>"],
                DocsCode.Collect(new StackPanel { Children = { card } }));
        });
    }

    [Fact]
    public void Build_Prints_Style_Classes_Attached_Properties_And_Null()
    {
        SampleHeadless.Run(() =>
        {
            var box = new CheckBox { Classes = { "data-active", "new" }, IsThreeState = true, IsChecked = null };
            AutomationProperties.SetIsRequiredForForm(box, true);
            DocsCode.SetAttributes(box, "Classes, AutomationProperties.IsRequiredForForm, IsChecked");

            Assert.Equal(
                "<CheckBox Classes=\"data-active new\" AutomationProperties.IsRequiredForForm=\"True\" IsChecked=\"{x:Null}\" />",
                DocsCode.Build(box));
        });
    }

    [Fact]
    public void Build_Escapes_Classes_For_Axaml()
    {
        SampleHeadless.Run(() =>
        {
            var border = new Border();
            Tw.SetClass(border, "[&.is-published]:bg-amber-200");

            Assert.Equal("<Border tw:Tw.Class=\"[&amp;.is-published]:bg-amber-200\" />", DocsCode.Build(border));
        });
    }

    [Fact]
    public void Source_Loads_The_Picture_And_Prints_Its_Address()
    {
        SampleHeadless.Run(() =>
        {
            var image = new Image();
            DocsCode.SetSource(image, "avares://TailwindCSS.Avalonia.Sample/Assets/shapes.png");

            Assert.Equal(new Size(200, 100), image.Source?.Size);
            Assert.Equal("<Image Source=\"avares://TailwindCSS.Avalonia.Sample/Assets/shapes.png\" />", DocsCode.Build(image));
        });
    }

    [Fact]
    public void Data_Sets_The_Shape_And_Prints_Its_Text()
    {
        SampleHeadless.Run(() =>
        {
            var path = new Path();
            DocsCode.SetData(path, "M0,0 L8,0 L8,4 Z");

            Assert.Equal(new Size(8, 4), path.Data?.Bounds.Size);
            Assert.Equal("<Path Data=\"M0,0 L8,0 L8,4 Z\" />", DocsCode.Build(path));
        });
    }

    [Fact]
    public void Build_Rejects_A_Value_That_Has_No_Text()
    {
        SampleHeadless.Run(() =>
        {
            var path = new Path { Data = Geometry.Parse("M0,0 L8,0 L8,4 Z") };
            DocsCode.SetAttributes(path, "Data");

            Assert.Throws<ArgumentException>(() => DocsCode.Build(path));
        });
    }

    [Fact]
    public void Build_Rejects_An_Unknown_Attribute()
    {
        SampleHeadless.Run(() =>
        {
            var border = new Border();
            DocsCode.SetAttributes(border, "Widht");

            Assert.Throws<ArgumentException>(() => DocsCode.Build(border));
        });
    }
}
