using BabyTime.Models;
using System.Globalization;
using SkiaSharp;

namespace BabyTime.Services;

internal sealed class BabyPdfDocument : IDisposable
{
    private const float Width = 595, Height = 842, Margin = 44, BodyWidth = Width - 2 * Margin;
    private static readonly SKColor Ink = new(27, 44, 49), Slate = new(80, 105, 110),
        Teal = new(21, 100, 91), Rule = new(215, 227, 227), Paper = new(239, 247, 246);

    private readonly MemoryStream stream = new();
    private readonly SKDocument document;
    private readonly SKTypeface regularFace, boldFace;
    private readonly SKFont small, body, bold, heading, title;
    private readonly SKPaint paint = new() { IsAntialias = true };
    private readonly string documentTitle;
    private readonly string generated;
    private readonly CancellationToken cancellation;
    private SKCanvas canvas = null!;
    private float y;
    private int page;

    public BabyPdfDocument(string documentTitle, string generated, CancellationToken cancellation)
    {
        this.documentTitle = documentTitle;
        this.generated = generated;
        this.cancellation = cancellation;
        var chinese = CultureInfo.CurrentUICulture.Name == "zh-CN";
        regularFace = chinese
            ? SKTypeface.FromFile(Path.Combine(AppContext.BaseDirectory, "PdfFonts", "NotoSansCJKsc-Regular.otf"))
              ?? LoadFont(false)
            : LoadFont(false);
        boldFace = chinese ? regularFace : LoadFont(true);
        small = new(regularFace, 9);
        body = new(regularFace, 11);
        bold = new(boldFace, 11) { Embolden = chinese };
        heading = new(boldFace, 17) { Embolden = chinese };
        title = new(boldFace, 25) { Embolden = chinese };
        document = SKDocument.CreatePdf(stream, new SKDocumentPdfMetadata { Title = documentTitle, Creator = "BabyTime" });
        AddPage();
        Text(documentTitle, Margin, y, title, Ink);
        y += 35;
    }

    public void Section(string name)
    {
        Reserve(80);
        y += 10;
        Paragraph(name, heading, Teal);
        y += 3;
        Line(Margin, y, Width - Margin, y, Rule);
        y += 23;
    }

    public void Entry(string name, string? facts = null, string? notes = null)
    {
        Reserve(50);
        Paragraph(name, bold, Ink);
        if (!string.IsNullOrWhiteSpace(facts)) Paragraph(facts, small, Slate);
        if (!string.IsNullOrWhiteSpace(notes)) Paragraph(notes, body, Ink);
        y += 11;
    }

    public void Empty(string text)
    {
        Paragraph(text, body, Slate);
        y += 12;
    }

    public void Link(string label, string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var address) || address.Scheme is not ("http" or "https")) return;
        foreach (var line in Wrap(label, small))
        {
            Reserve(16);
            Text(line, Margin, y, small, Teal);
            canvas.DrawUrlAnnotation(new SKRect(Margin, y - 10, Margin + small.MeasureText(line), y + 3), address.AbsoluteUri);
            y += 15;
        }
    }

    public bool Photo(string file)
    {
        cancellation.ThrowIfCancellationRequested();
        using var codec = SKCodec.Create(file);
        if (codec is null || codec.Info.Width <= 0 || codec.Info.Height <= 0 ||
            (long)codec.Info.Width * codec.Info.Height > 40_000_000) return false;
        using var source = SKBitmap.Decode(codec);
        if (source is null) return false;
        // Album photos are thumbnails in the dossier. Embed a single compact JPEG per row.
        var ratio = Math.Min(1, 420f / Math.Max(source.Width, source.Height));
        using var resized = source.Resize(new SKImageInfo(Math.Max(1, (int)(source.Width * ratio)), Math.Max(1, (int)(source.Height * ratio))),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        if (resized is null) return false;
        using var raster = SKImage.FromBitmap(resized);
        using var jpeg = raster.Encode(SKEncodedImageFormat.Jpeg, 78);
        using var image = SKImage.FromEncodedData(jpeg);
        if (image is null) return false;
        var scale = Math.Min(250f / image.Width, 144f / image.Height);
        var height = image.Height * scale;
        Reserve(height + 16);
        canvas.DrawImage(image, new SKRect(Margin, y - 7, Margin + image.Width * scale, y - 7 + height),
            new SKSamplingOptions(SKFilterMode.Linear));
        y += height + 12;
        return true;
    }

    public void MeasurementChart(MeasurementKind kind, IReadOnlyList<Measurement> measurements)
    {
        if (measurements.Count == 0) return;
        Reserve(176);
        var top = y;
        var left = Margin + 58;
        var right = Width - Margin - 9;
        var bottom = top + 110;
        var axis = MeasurementAxis.For(kind, measurements);
        var type = MeasurementType.For(kind);
        var first = measurements[0].MeasuredAt;
        var last = measurements[^1].MeasuredAt;
        float Y(decimal value) => bottom - 100f * (float)((value - axis.Lower) / (axis.Upper - axis.Lower));
        float X(DateTimeOffset time) => first == last ? (left + right) / 2 : left + (right - left) * (float)((time - first) / (last - first));

        paint.Color = Paper;
        canvas.DrawRoundRect(new SKRect(Margin, top - 7, Width - Margin, bottom + 26), 6, 6, paint);
        if (kind == MeasurementKind.Temperature)
        {
            paint.Color = new SKColor(219, 240, 226);
            canvas.DrawRect(new SKRect(left, Y(TemperatureReading.NormalMaximum), right, Y(TemperatureReading.NormalMinimum)), paint);
        }
        foreach (var value in axis.Ticks())
        {
            var row = Y(value);
            Line(left, row, right, row, Rule);
            Text(type.Format(value), left - 8, row + 3, small, Slate, SKTextAlign.Right);
        }
        using var builder = new SKPathBuilder();
        builder.MoveTo(X(first), Y(measurements[0].Value));
        foreach (var point in measurements.Skip(1)) builder.LineTo(X(point.MeasuredAt), Y(point.Value));
        paint.Color = Teal;
        paint.IsStroke = true;
        paint.StrokeWidth = 1.8f;
        using var path = builder.Detach();
        canvas.DrawPath(path, paint);
        paint.IsStroke = false;
        foreach (var point in measurements) canvas.DrawCircle(X(point.MeasuredAt), Y(point.Value), 2.5f, paint);
        Text(FeedingTime.Local(first).ToString("d MMM yyyy"), left, bottom + 17, small, Slate);
        if (FeedingTime.Today(first) != FeedingTime.Today(last))
            Text(FeedingTime.Local(last).ToString("d MMM yyyy"), right, bottom + 17, small, Slate, SKTextAlign.Right);
        y = bottom + 51;
    }

    public byte[] Finish()
    {
        document.EndPage();
        document.Close();
        return stream.ToArray();
    }

    private void Reserve(float amount)
    {
        cancellation.ThrowIfCancellationRequested();
        if (y + amount > Height - 58)
        {
            document.EndPage();
            AddPage();
        }
    }

    private void AddPage()
    {
        canvas = document.BeginPage(Width, Height);
        page++;
        paint.Color = Teal;
        canvas.DrawRoundRect(new SKRect(Margin, 34, Margin + 22, 38), 2, 2, paint);
        Text("BabyTime", Margin + 30, 40, bold, Ink);
        Text(generated, Width - Margin, 40, small, Slate, SKTextAlign.Right);
        Line(Margin, 52, Width - Margin, 52, Rule);
        Line(Margin, Height - 41, Width - Margin, Height - 41, Rule);
        Text(page.ToString(CultureInfo.CurrentCulture), Width - Margin, Height - 26, small, Slate, SKTextAlign.Right);
        y = 85;
    }

    private void Paragraph(string text, SKFont font, SKColor color)
    {
        foreach (var line in Wrap(text, font))
        {
            Reserve(16);
            Text(line, Margin, y, font, color);
            y += Math.Max(15, font.Size + 3);
        }
    }

    private static IEnumerable<string> Wrap(string text, SKFont font)
    {
        foreach (var paragraph in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var line = "";
            foreach (var word in paragraph.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            {
                var joined = line.Length == 0 ? word : line + " " + word;
                if (font.MeasureText(joined) <= BodyWidth) { line = joined; continue; }

                if (line.Length > 0) yield return line;
                line = "";
                if (font.MeasureText(word) <= BodyWidth) { line = word; continue; }

                var elements = StringInfo.GetTextElementEnumerator(word);
                while (elements.MoveNext())
                {
                    var element = elements.GetTextElement();
                    if (line.Length > 0 && font.MeasureText(line + element) > BodyWidth)
                    {
                        yield return line;
                        line = "";
                    }
                    line += element;
                }
            }
            yield return line;
        }
    }

    private void Text(string text, float x, float baseline, SKFont font, SKColor color, SKTextAlign align = SKTextAlign.Left)
    {
        paint.Color = color;
        canvas.DrawText(text, x, baseline, align, font, paint);
    }

    private void Line(float x1, float y1, float x2, float y2, SKColor color)
    {
        paint.Color = color;
        paint.StrokeWidth = 0.7f;
        canvas.DrawLine(x1, y1, x2, y2, paint);
    }

    private static SKTypeface LoadFont(bool bold)
    {
        var path = OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), bold ? "segoeuib.ttf" : "segoeui.ttf")
            : "/usr/share/fonts/truetype/dejavu/" + (bold ? "DejaVuSans-Bold.ttf" : "DejaVuSans.ttf");
        return (File.Exists(path) ? SKTypeface.FromFile(path) : null)
            ?? SKTypeface.FromFamilyName("sans-serif", bold ? SKFontStyle.Bold : SKFontStyle.Normal);
    }

    public void Dispose()
    {
        document.Dispose();
        stream.Dispose();
        small.Dispose();
        body.Dispose();
        bold.Dispose();
        heading.Dispose();
        title.Dispose();
        regularFace.Dispose();
        if (!ReferenceEquals(boldFace, regularFace)) boldFace.Dispose();
        paint.Dispose();
    }
}
