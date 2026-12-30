using System.IO;
using Newtonsoft.Json.Linq;

namespace TwClass.VisualStudio.Tests;

public class ClassContextTests
{
    /// <summary>
    /// The cases the VS Code extension is tested with too.
    /// </summary>
    private static readonly JArray Cases = LoadCases();

    public static TheoryData<string> CaseNames => [.. Cases.Select(static item => (string)item["name"]!)];

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Find_Matches_Shared_Case(string name)
    {
        var item = Cases.Single(item => (string?)item["name"] == name);

        var context = ClassContext.Find((string)item["before"]!, (string)item["after"]!);

        if (item["expected"] is not JObject expected)
        {
            Assert.Null(context);
            return;
        }

        Assert.NotNull(context);
        Assert.Equal(expected["variants"]!.Select(static variant => (string)variant!), context.Variants);
        Assert.Equal((string?)expected["partial"], context.Partial);
        Assert.Equal((int)expected["after"]!, context.After);

        var place = expected["variable"];
        Assert.Equal((string?)place?["before"], context.Variable?.Before);
        Assert.Equal((string?)place?["closing"], context.Variable?.Closing);
        Assert.Equal((string?)place?["rest"], context.Variable?.Rest);
    }

    private static JArray LoadCases()
    {
        using var stream = typeof(ClassContextTests).Assembly.GetManifestResourceStream("context-cases.json");
        using var reader = new StreamReader(stream!);
        return JArray.Parse(reader.ReadToEnd());
    }
}
