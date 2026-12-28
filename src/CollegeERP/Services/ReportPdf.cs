using System.Globalization;
using System.Reflection;
using CollegeERP.Models;
using Microsoft.Extensions.Localization;
using SkiaSharp;
using SkiaSharp.HarfBuzz;

namespace CollegeERP.Services;

// Draws one report on A4 pages. The font comes with the application, so Hindi and Marathi do not depend on the server.
public sealed class ReportPdf(Report report, byte[]? logo, IStringLocalizer localizer)
{
    private const float Margin = 36, TextSize = 9, LineHeight = 13, CellPadding = 3, LogoHeight = 48, LogoWidth = 160;
    private static readonly SKTypeface Regular = Load("Mukta-Regular.ttf"), Bold = Load("Mukta-Bold.ttf");

    private readonly bool _isWide = report.Columns.Count > 6;
    private float PageWidth => _isWide ? 842 : 595;
    private float PageHeight => _isWide ? 595 : 842;

    public byte[] Create()
    {
        // The number of pages is known only after everything was placed once.
        var pages = Draw(new MemoryStream(), 0);
        using var stream = new MemoryStream();
        Draw(stream, pages);
        return stream.ToArray();
    }

    // Splits a text by script, because the shaper joins letters correctly only within one script.
    public static IReadOnlyList<string> SplitScripts(string text)
    {
        var runs = new List<string>();
        var (start, current) = (0, (bool?)null);
        for (var i = 0; i < text.Length; i++)
        {
            // Spaces, digits and punctuation belong to either. The joiners are needed inside Devanagari words.
            bool? isDevanagari = text[i] is >= '\u0900' and <= '\u097F' or >= '\uA8E0' and <= '\uA8FF' ? true : char.IsLetter(text[i]) ? false : null;
            if (isDevanagari is null)
            {
                continue;
            }

            if (current is not null && current != isDevanagari)
            {
                runs.Add(text[start..i]);
                start = i;
            }

            current = isDevanagari;
        }

        if (start < text.Length) runs.Add(text[start..]);
        return runs;
    }

    private int Draw(Stream stream, int pages)
    {
        using var regular = new SKShaper(Regular);
        using var bold = new SKShaper(Bold);
        using var document = SKDocument.CreatePdf(stream, new SKDocumentPdfMetadata { Title = report.Title, Author = report.Institution, Creation = DateTime.UtcNow });
        using var black = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        using var line = new SKPaint { Color = SKColors.LightGray, StrokeWidth = 0.5f, Style = SKPaintStyle.Stroke };
        using var shade = new SKPaint { Color = new SKColor(238, 238, 238) };
        var (page, y) = (0, 0f);
        SKCanvas canvas = null!;
        var unit = (PageWidth - 2 * Margin) / (float)report.Columns.Sum(c => c.Width);
        var widths = report.Columns.Select(c => (float)c.Width * unit).ToList();

        float Measure(string text, bool isBold, float size)
        {
            using var font = new SKFont(isBold ? Bold : Regular, size);
            return SplitScripts(text).Sum(run => (isBold ? bold : regular).Shape(run, font).Width);
        }

        void Text(string text, float x, float baseline, bool isBold = false, float size = TextSize)
        {
            using var font = new SKFont(isBold ? Bold : Regular, size);
            foreach (var run in SplitScripts(text))
            {
                var shaper = isBold ? bold : regular;
                canvas.DrawShapedText(shaper, run, x, baseline, SKTextAlign.Left, font, black);
                x += shaper.Shape(run, font).Width;
            }
        }

        // Breaks at spaces, and inside a word only when it is wider than the whole space for it.
        List<string> Wrap(string text, float width, bool isBold = false, float size = TextSize)
        {
            var (lines, current) = (new List<string>(), "");
            foreach (var word in text.Split(' '))
            {
                var longer = current.Length == 0 ? word : current + " " + word;
                if (Measure(longer, isBold, size) <= width)
                {
                    current = longer;
                    continue;
                }

                if (current.Length > 0) lines.Add(current);
                current = "";
                // A letter with its vowel signs is one element and stays together.
                foreach (var letter in Letters(StringInfo.GetTextElementEnumerator(word)))
                {
                    if (current.Length > 0 && Measure(current + letter, isBold, size) > width)
                    {
                        lines.Add(current);
                        current = "";
                    }

                    current += letter;
                }
            }

            lines.Add(current);
            return lines;
        }

        void StartPage()
        {
            canvas = document.BeginPage(PageWidth, PageHeight);
            page++;
            y = Margin;
            var footer = localizer["Page {0} of {1}", page, pages].Value;
            Text(footer, PageWidth - Margin - Measure(footer, false, 8), PageHeight - 18, size: 8);
        }

        void Cells(IReadOnlyList<string> values, bool isBold)
        {
            var cells = values.Select((v, i) => Wrap(v, widths[i] - 2 * CellPadding, isBold)).ToList();
            var height = cells.Max(c => c.Count) * LineHeight + 2;
            if (y + height > PageHeight - Margin)
            {
                document.EndPage();
                StartPage();
                Headings();
            }

            if (isBold) canvas.DrawRect(Margin, y, PageWidth - 2 * Margin, height, shade);
            var x = Margin;
            for (var i = 0; i < cells.Count; i++)
            {
                for (var n = 0; n < cells[i].Count; n++) Text(cells[i][n], x + CellPadding, y + 10 + n * LineHeight, isBold);
                x += widths[i];
            }

            y += height;
            canvas.DrawLine(Margin, y, PageWidth - Margin, y, line);
        }

        void Headings() => Cells(report.Columns.Select(c => c.Name).ToList(), true);

        // One line over the whole width. need: keeps a group name together with its first row.
        void Line(string text, bool isBold, float size = TextSize, int need = 1, bool isInTable = true)
        {
            foreach (var part in Wrap(text, PageWidth - 2 * Margin - 2 * CellPadding, isBold, size))
            {
                if (y + need * (size + 5) > PageHeight - Margin)
                {
                    document.EndPage();
                    StartPage();
                    if (isInTable) Headings();
                }

                Text(part, Margin + CellPadding, y + size + 2, isBold, size);
                y += size + 5;
            }
        }

        StartPage();
        using var picture = logo is null ? null : SKImage.FromEncodedData(logo);
        if (picture is not null)
        {
            var scale = Math.Min(LogoHeight / picture.Height, LogoWidth / picture.Width);
            canvas.DrawImage(picture, SKRect.Create(Margin + CellPadding, y, picture.Width * scale, picture.Height * scale), new SKSamplingOptions(SKCubicResampler.Mitchell));
            y += picture.Height * scale + 6;
        }

        Line(report.Institution, true, 14, isInTable: false);
        Line(report.Title, true, 12, isInTable: false);
        foreach (var filter in report.Filters) Line($"{filter.Name}: {filter.Value}", false, isInTable: false);
        Line($"{localizer["Date"].Value}: {report.Date:dd MMM yyyy}", false, isInTable: false);
        y += 6;
        Headings();
        foreach (var group in report.Groups)
        {
            y += 4;
            if (group.Name is not null) Line(group.Name, true, 10, need: 4);
            foreach (var row in group.Rows) Cells(row, false);
            Line(localizer["Total: {0}", group.Rows.Count], true);
        }

        y += 6;
        Line(localizer["Grand total: {0}", report.Total], true, 11, isInTable: false);
        document.EndPage();
        document.Close();
        return page;
    }

    private static IEnumerable<string> Letters(TextElementEnumerator letters)
    {
        while (letters.MoveNext()) yield return letters.GetTextElement();
    }

    private static SKTypeface Load(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CollegeERP.Fonts." + name)!;
        return SKTypeface.FromStream(stream);
    }
}
