using System.Text;
using System.Text.RegularExpressions;
using SkiaSharp;

namespace Infrastructure.Services.AiChat;

/// <summary>
/// The first page of a customer document as a picture: the Mebisoft logo on top, a title and a subtitle in the exact middle,
/// the same design as the top of the BOD View card in the dashboard. The background is transparent, so the page shows
/// through. The picture is upright and fills most of an A4 or Letter page, which puts the text in the middle of that page.
/// The content keeps <see cref="Padding"/> from every edge.
/// </summary>
internal static partial class CoverImage
{
    public const int Width = 1920;
    public const int Height = 2560;

    private const float LogoWidth = 420;
    private const float LogoViewBoxWidth = 116;
    private const float SubtitleGap = 36;
    private const float Padding = 96;
    private const int MaxTitleLines = 3;

    private static float ContentWidth => Width - 2 * Padding;

    private static readonly float[] TitleSizes = [128, 112, 96, 80];
    private static readonly SKColor TitleColor = SKColor.Parse("#17251e");
    private static readonly SKColor SubtitleColor = SKColor.Parse("#5b6b63");
    private static readonly SKColor LogoColor = SKColor.Parse("#fd3f00");

    private static readonly Lazy<SKTypeface> Bold = new(() => Typeface("BeVietnamPro-Bold.ttf"));
    private static readonly Lazy<SKTypeface> Regular = new(() => Typeface("BeVietnamPro-Regular.ttf"));
    private static readonly Lazy<string[]> LogoPaths = new(() =>
    {
        using var reader = new StreamReader(Asset("mebisoft-logo.svg"));
        return [.. SvgPathRegex().Matches(reader.ReadToEnd()).Select(m => m.Groups[1].Value)];
    });

    /// <summary>One line of composed characters, which is what the font has glyphs for.</summary>
    public static string Clean(string? text) =>
        WhitespaceRegex().Replace(text ?? string.Empty, " ").Trim().Normalize(NormalizationForm.FormC);

    /// <summary>The characters of a cleaned text that would come out as empty boxes.</summary>
    public static string MissingCharacters(string text)
    {
        using var font = Font(Bold.Value, TitleSizes[0]);
        return string.Concat(text.EnumerateRunes().Distinct().Where(rune => font.GetGlyph(rune.Value) == 0));
    }

    public static byte[] DrawPng(string title, string subtitle)
    {
        using var surface = SKSurface.Create(new SKImageInfo(Width, Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);
        DrawLogo(canvas);

        using var subtitleFont = Font(Regular.Value, 60);
        var subtitleLines = BalancedLines(subtitleFont, subtitle);
        using var titleFont = TitleFont(title);
        var titleLines = BalancedLines(titleFont, title);

        var titleLine = titleFont.Size * 1.2f;
        var subtitleLine = subtitleFont.Size * 1.4f;
        var gap = subtitleLines.Count > 0 ? SubtitleGap : 0;
        var top = (Height - titleLines.Count * titleLine - gap - subtitleLines.Count * subtitleLine) / 2;
        DrawLines(canvas, titleFont, TitleColor, titleLines, top, titleLine);
        DrawLines(canvas, subtitleFont, SubtitleColor, subtitleLines, top + titleLines.Count * titleLine + gap, subtitleLine);

        using var image = surface.Snapshot();
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }

    private static void DrawLogo(SKCanvas canvas)
    {
        using var paint = new SKPaint { Color = LogoColor, IsAntialias = true };
        canvas.Save();
        canvas.Translate((Width - LogoWidth) / 2, Padding);
        canvas.Scale(LogoWidth / LogoViewBoxWidth);
        foreach (var data in LogoPaths.Value)
        {
            using var path = SKPath.ParseSvgPathData(data);
            canvas.DrawPath(path, paint);
        }

        canvas.Restore();
    }

    /// <summary>Draws centered lines downwards from <paramref name="top"/>, the letters in the middle of their line height.</summary>
    private static void DrawLines(
        SKCanvas canvas, SKFont font, SKColor color, List<string> lines, float top, float lineHeight)
    {
        using var paint = new SKPaint { Color = color, IsAntialias = true };
        var baseline = top + (lineHeight - font.Metrics.Ascent - font.Metrics.Descent) / 2;
        for (var i = 0; i < lines.Count; i++)
            canvas.DrawText(lines[i], Width / 2f, baseline + i * lineHeight, SKTextAlign.Center, font, paint);
    }

    private static SKFont TitleFont(string title)
    {
        foreach (var size in TitleSizes)
        {
            var font = Font(Bold.Value, size);
            if (size == TitleSizes[^1] || Wrap(font, title, ContentWidth).Count <= MaxTitleLines)
                return font;
            font.Dispose();
        }

        throw new InvalidOperationException("No title size.");
    }

    /// <summary>As few lines as fit the width, then as even as possible, so the last one is not a single word.</summary>
    private static List<string> BalancedLines(SKFont font, string text)
    {
        var lines = Wrap(font, text, ContentWidth);
        float narrow = 0, wide = ContentWidth;
        while (wide - narrow > 4)
        {
            var middle = (narrow + wide) / 2;
            var candidate = Wrap(font, text, middle);
            if (candidate.Count > lines.Count || candidate.Any(line => font.MeasureText(line) > middle))
            {
                narrow = middle;
            }
            else
            {
                wide = middle;
                lines = candidate;
            }
        }

        return lines;
    }

    private static List<string> Wrap(SKFont font, string text, float width)
    {
        var lines = new List<string>();
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (lines.Count > 0 && font.MeasureText($"{lines[^1]} {word}") <= width)
                lines[^1] += $" {word}";
            else
                lines.Add(word);
        }

        return lines;
    }

    private static SKFont Font(SKTypeface typeface, float size) =>
        new(typeface, size) { Edging = SKFontEdging.Antialias, Subpixel = true, Hinting = SKFontHinting.None };

    private static SKTypeface Typeface(string fileName)
    {
        using var stream = Asset(fileName);
        return SKTypeface.FromStream(stream) ?? throw new InvalidOperationException($"Font {fileName} cannot be read.");
    }

    private static Stream Asset(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "Cover", fileName);
        if (!File.Exists(path))
            throw new InvalidOperationException($"Asset file {fileName} is missing.");
        return File.OpenRead(path);
    }

    [GeneratedRegex("<path[^>]*\\sd=\"([^\"]+)\"")]
    private static partial Regex SvgPathRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
