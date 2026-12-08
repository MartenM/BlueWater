namespace Bluewater.Core.Services.Featured;

internal static class FeaturedText
{
    private const int MaxSummaryLength = 240;

    /// <summary>Cuts a summary at a word boundary so a card stays compact; null/blank becomes null.</summary>
    public static string? Summarize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        text = text.Trim();
        if (text.Length <= MaxSummaryLength)
        {
            return text;
        }

        var cut = text.LastIndexOf(' ', MaxSummaryLength);
        return text[..(cut > 0 ? cut : MaxSummaryLength)].TrimEnd(' ', ',', '.', ';', ':') + "…";
    }
}
