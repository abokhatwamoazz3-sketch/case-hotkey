using System.Globalization;
using CaseHotkey.Core;
using Xunit;

public class CaseConverterTests
{
    private static string C(string s, TextCase c, CaseOptions? o = null) => CaseConverter.Convert(s, c, o);

    [Theory]
    [InlineData("hello World", "HELLO WORLD")]
    [InlineData("straße", "STRASSE")]
    [InlineData("élan vital", "ÉLAN VITAL")]
    [InlineData("привет мир", "ПРИВЕТ МИР")]
    [InlineData("123 abc!", "123 ABC!")]
    public void Upper(string input, string expected)
    {
        // .NET keeps ß as one letter when upper-casing, so accept either form.
        var got = C(input, TextCase.Upper);
        Assert.True(got == expected || got == expected.Replace("SS", "ß"), got);
    }

    [Theory]
    [InlineData("HELLO World", "hello world")]
    [InlineData("ÉLAN", "élan")]
    [InlineData("ΣΟΦΙΑ", "σοφια")]
    public void Lower(string input, string expected) => Assert.Equal(expected, C(input, TextCase.Lower));

    [Theory]
    [InlineData("the lord of the rings", "The Lord of the Rings")]
    [InlineData("a tale of two cities", "A Tale of Two Cities")]
    [InlineData("what are you looking at", "What Are You Looking At")]
    [InlineData("don't stop me now", "Don't Stop Me Now")]
    [InlineData("a well-known fact", "A Well-Known Fact")]
    [InlineData("star wars: a new hope", "Star Wars: A New Hope")]
    [InlineData("HELLO WORLD", "Hello World")]
    [InlineData("how NASA builds a rocket", "How NASA Builds a Rocket")]
    [InlineData("café au lait", "Café Au Lait")]
    public void Title(string input, string expected) => Assert.Equal(expected, C(input, TextCase.Title));

    [Fact]
    public void Title_can_change_acronyms_when_asked()
    {
        var o = new CaseOptions { KeepAcronyms = false };
        Assert.Equal("How Nasa Builds a Rocket", C("how NASA builds a rocket", TextCase.Title, o));
    }

    [Fact]
    public void Title_uses_the_small_word_list_given()
    {
        var o = new CaseOptions { SmallWords = new() { "with" } };
        Assert.Equal("Walking with the Dog", C("walking with the dog", TextCase.Title, new CaseOptions { SmallWords = new() { "with", "the" } }));
        Assert.Equal("Walking with The Dog", C("walking with the dog", TextCase.Title, o));
    }

    [Theory]
    [InlineData("THIS IS LOUD. AND THIS TOO!", "This is loud. And this too!")]
    [InlineData("hello there. how are you? fine", "Hello there. How are you? Fine")]
    [InlineData("i think i'm ready", "I think I'm ready")]
    [InlineData("we met the NASA team", "We met the NASA team")]
    [InlineData("version 3.5 is out. e.g. today", "Version 3.5 is out. E.g. today")]
    [InlineData("  leading spaces", "  Leading spaces")]
    [InlineData("ask dr. jones. she knows", "Ask dr. jones. She knows")]
    [InlineData("i said no. then i left", "I said no. Then I left")]
    [InlineData("\"quoted start\" here", "\"Quoted start\" here")]
    public void Sentence(string input, string expected) => Assert.Equal(expected, C(input, TextCase.Sentence));

    [Fact]
    public void Sentence_lone_i_can_be_turned_off()
    {
        var o = new CaseOptions { CapitalizeLoneI = false };
        Assert.Equal("Vado i miei amici", C("VADO I MIEI AMICI", TextCase.Sentence, o));
    }

    [Theory]
    [InlineData(TextCase.Upper)]
    [InlineData(TextCase.Lower)]
    [InlineData(TextCase.Title)]
    [InlineData(TextCase.Sentence)]
    public void Keeps_line_breaks_tabs_and_spacing_exactly(TextCase c)
    {
        var input = "first line here\r\n\tsecond  line\n\nthird";
        var output = C(input, c);
        Assert.Equal(input.Length, output.Length);
        for (var i = 0; i < input.Length; i++)
            if (!char.IsLetter(input[i])) Assert.Equal(input[i], output[i]);
    }

    [Fact]
    public void Each_line_starts_a_sentence_and_a_title()
    {
        Assert.Equal("One\nTwo\nThree", C("one\ntwo\nthree", TextCase.Sentence));
        Assert.Equal("Of Mice\nThe End", C("of mice\nthe end", TextCase.Title));
    }

    [Fact]
    public void Handles_characters_outside_the_basic_plane()
    {
        // 𐐨 (Deseret small letter) has an upper-case partner 𐐀 outside the BMP.
        Assert.Equal("𐐀𐐀 OK 😀", C("𐐨𐐨 ok 😀", TextCase.Upper));
        Assert.Equal("𐐨𐐨 ok 😀", C("𐐀𐐀 OK 😀", TextCase.Lower));
        Assert.Equal("Emoji 😀 Stays", C("emoji 😀 stays", TextCase.Title));
    }

    [Fact]
    public void Combining_marks_stay_with_their_letter()
    {
        var decomposed = "e\u0301cole"; // é written as e + accent
        Assert.Equal("E\u0301cole", C(decomposed, TextCase.Title));
    }

    [Fact]
    public void Turkish_rules_only_when_asked()
    {
        Assert.Equal("ISTANBUL", C("istanbul", TextCase.Upper));
        var tr = new CaseOptions { Culture = new CultureInfo("tr-TR") };
        Assert.Equal("İSTANBUL", C("istanbul", TextCase.Upper, tr));
    }

    [Fact]
    public void Text_without_letters_is_unchanged()
    {
        foreach (var c in Enum.GetValues<TextCase>())
            Assert.Equal("123 - 456!", C("123 - 456!", c));
        Assert.Equal("", C("", TextCase.Upper));
    }

    [Fact]
    public void Arabic_has_no_case_and_is_left_as_is()
    {
        var s = "مرحبا بالعالم";
        foreach (var c in Enum.GetValues<TextCase>()) Assert.Equal(s, C(s, c));
        Assert.Null(CaseConverter.NextInCycle(s));
    }
}

public class CycleTests
{
    [Theory]
    [InlineData("hello world", TextCase.Lower)]
    [InlineData("HELLO WORLD", TextCase.Upper)]
    [InlineData("Hello World", TextCase.Title)]
    [InlineData("Hello world", TextCase.Sentence)]
    [InlineData("hELLo", null)]
    public void Detects_the_current_case(string text, TextCase? expected) => Assert.Equal(expected, CaseConverter.Detect(text));

    [Fact]
    public void Cycle_goes_through_every_case_and_comes_back()
    {
        var text = "the quick fox";
        var seen = new List<string> { text };
        for (var i = 0; i < 4; i++)
        {
            var next = CaseConverter.NextInCycle(text);
            Assert.NotNull(next);
            text = CaseConverter.Convert(text, next!.Value);
            seen.Add(text);
        }
        Assert.Equal(new[] { "the quick fox", "THE QUICK FOX", "The Quick Fox", "The quick fox", "the quick fox" }, seen);
    }

    [Fact]
    public void Mixed_case_goes_to_upper_first()
    {
        Assert.Equal(TextCase.Upper, CaseConverter.NextInCycle("hELLo wOrld"));
    }

    [Fact]
    public void Cycle_skips_a_case_that_would_change_nothing()
    {
        // "Hello" is both Sentence and Title: after Upper the cycle must not stop on Title then Sentence twice.
        var next = CaseConverter.NextInCycle("Hello");
        Assert.Equal(TextCase.Lower, next);
        Assert.Equal(TextCase.Upper, CaseConverter.NextInCycle("hello"));
        Assert.Equal(TextCase.Title, CaseConverter.NextInCycle("HELLO"));
        // HELLO -> Title gives "Hello", which differs, so Title is used.
        Assert.Equal("Hello", CaseConverter.Convert("HELLO", TextCase.Title));
    }
}

public class ReadmeExampleTests
{
    // The table at the top of README.md. If this test changes, update the README too.
    [Theory]
    [InlineData(TextCase.Upper, "THE NASA TEAM. IT'S READY")]
    [InlineData(TextCase.Lower, "the nasa team. it's ready")]
    [InlineData(TextCase.Title, "The NASA Team. It's Ready")]
    [InlineData(TextCase.Sentence, "The NASA team. It's ready")]
    public void Readme_table_is_true(TextCase c, string expected) =>
        Assert.Equal(expected, CaseConverter.Convert("the NASA team. it's ready", c));
}
