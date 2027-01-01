using Scribe.Core.Cleanup;

namespace Scribe.Core.Tests;

public sealed class ModelTextFilterTests
{
    [Fact]
    public void Ordinary_text_comes_back_as_the_same_instance()
    {
        const string text = "Hello, world.\r\n\t- caf\u00e9 \u4f60\u597d \ud83d\ude00 \u200d";

        Assert.Same(text, ModelTextFilter.Clean(text));
    }

    [Fact]
    public void Characters_that_act_on_the_target_are_removed()
    {
        Assert.Equal("[31mred", ModelTextFilter.Clean("\u001b[31mred"));
        Assert.Equal("ls", ModelTextFilter.Clean("l\u000f\u0003\u0000s\u007f\u009b"));
        Assert.Equal("rm file", ModelTextFilter.Clean("rm \u202e\u2066file\u2069\u202c"));
    }

    [Fact]
    public void Unicode_line_separators_become_line_breaks() =>
        Assert.Equal("a\nb\nc\nd", ModelTextFilter.Clean("a\u2028b\u2029c\u0085d"));

    [Fact]
    public void A_cleaned_dictation_never_carries_an_escape_sequence()
    {
        Assert.True(TextCleanupService.TrySanitize("Please list\u001b]0;x\u0007 the files.", "please list the files", out var text));
        Assert.DoesNotContain(text, char.IsControl);
    }

    [Theory]
    [InlineData("https://example.openai.azure.com/", true)]
    [InlineData("http://example.openai.azure.com/", false)]
    [InlineData("http://localhost:8080/", true)]
    [InlineData("ftp://example.openai.azure.com/", false)]
    [InlineData("not an address", false)]
    [InlineData(null, false)]
    public void A_Foundry_key_or_token_is_only_sent_over_https(string? address, bool allowed) =>
        Assert.Equal(allowed, TextCleanupService.TryValidateAzureEndpoint(address, out _));

    [Fact]
    public void Text_without_spaces_gets_room_for_its_whole_answer()
    {
        var chinese = new string('\u4f60', 1_000);

        Assert.Equal(1_000, TokenEstimate.UnspacedCharacters(chinese));
        Assert.Equal(0, TokenEstimate.UnspacedCharacters("plain English words"));
        Assert.True(TextCleanupService.EstimateMaxTokens(chinese, CleanupProvider.OpenAiCompatible) >= 1_500);
    }
}
