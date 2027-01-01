using RaidAutopilot.Core.Localization;
using Xunit;

namespace RaidAutopilot.Tests;

public class LocalizationTests
{
    private const string SolutionFile = "RaidAutopilot.sln";

    public static TheoryData<string> Codes()
    {
        var codes = new TheoryData<string>();
        foreach (var language in Languages.All)
        {
            codes.Add(language.Code);
        }

        return codes;
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void EveryPluginStringIsTranslated(string code)
        => Assert.Empty(LocCheck.Problems(typeof(L), PluginFiles, code));

    [Theory]
    [MemberData(nameof(Codes))]
    public void EveryLibraryStringIsTranslated(string code)
        => Assert.Empty(LocCheck.Problems(typeof(UiText), LibraryFiles, code));

    [Fact]
    public void ACheckCatchesWhatIsWrongWithAFile()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, "de.json"),
                """{ "sample": { "greeting": "Hallo {1}", "empty": " ", "stale": "x", "count": { "one": "Eins", "other": "Viele" } } }""");

            var problems = LocCheck.Problems(typeof(Sample), folder, "de");

            Assert.Contains(problems, problem => problem.StartsWith("sample.greeting uses {1}"));
            Assert.Contains("sample.empty is empty", problems);
            Assert.Contains("sample.missing is missing", problems);
            Assert.Contains("sample.stale is in the file but no string uses it", problems);
            Assert.Contains(problems, problem => problem.StartsWith("sample.count.other uses {}"));
            Assert.DoesNotContain(problems, problem => problem.StartsWith("sample.count.one"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void AStringIsReadFromTheChosenLanguageAndFallsBackToEnglish()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var files = Directory.CreateDirectory(Path.Combine(folder, Loc.FolderName, Loc.LibraryFolderName)).Parent!.FullName;
            File.WriteAllText(Path.Combine(files, Loc.LibraryFolderName, "fr.json"),
                """{ "sample": { "greeting": "Salut {0}", "empty": "de la bibliothèque" } }""");
            File.WriteAllText(Path.Combine(files, "fr.json"),
                """{ "sample": { "empty": "du plugin", "count": { "one": "{0} mission", "other": "{0} missions" } } }""");

            Loc.Initialize("fr", folder);

            Assert.Equal("Salut Y'shtola", Loc.T(Sample.Greeting, "Y'shtola"));
            Assert.Equal("du plugin", Loc.T(Sample.Empty));
            Assert.Equal("Missing", Loc.T(Sample.Missing));
            Assert.Equal("0 mission", Loc.Plural(Sample.Count, 0));
            Assert.Equal("2 missions", Loc.Plural(Sample.Count, 2));
            Assert.Equal("Salut 3", new LocText(Sample.Greeting, 3).Shown);
            Assert.Equal("Hello 3", new LocText(Sample.Greeting, 3).English);

            var changes = 0;
            void Count() => changes++;
            Loc.Changed += Count;
            var before = Loc.Version;
            Loc.SetLanguage("tr");
            Loc.Changed -= Count;

            Assert.Equal(1, changes);
            Assert.NotEqual(before, Loc.Version);
            Assert.Equal("Hello Y'shtola", Loc.T(Sample.Greeting, "Y'shtola"));
            Assert.Equal("İ", Loc.Upper("i"));
        }
        finally
        {
            Loc.Initialize("en", folder);
            Directory.Delete(folder, recursive: true);
        }
    }

    private static string PluginFiles => Path.Combine(Root(), "RaidAutopilot", "Localization");

    private static string LibraryFiles => Path.Combine(Root(), "AutopilotUI", "AutopilotUI", "Localization");

    private static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, SolutionFile)))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException($"{SolutionFile} not found above the test output.");
    }

    private static class Sample
    {
        public static readonly LocString Greeting = new("sample.greeting", "Hello {0}");
        public static readonly LocString Empty = new("sample.empty", "Empty");
        public static readonly LocString Missing = new("sample.missing", "Missing");
        public static readonly LocPlural Count = new("sample.count", "{0} duty", "{0} duties");
    }
}
