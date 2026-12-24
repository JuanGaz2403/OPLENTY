using OPlenty.Shared.Dtos;
using SkiaSharp;

namespace OPlenty.Mobile.Services;

public interface IHsvAnalyzerService
{
    Task<HsvSummaryDto> AnalyzeFileAsync(string filePath);
    Task<HsvSummaryDto> AnalyzeStreamAsync(Stream imageStream);
    Task<string> CreateSampleLeafPngAsync();
}

/// <summary>
/// Extracción cromática HSV local usando SkiaSharp (redimensionado ≤ 256 px para bajo uso de RAM).
/// Envía solo el resumen numérico a Groq Cloud en lugar de la foto en base64 (~92 % menos tokens).
/// </summary>
public class HsvAnalyzerService : IHsvAnalyzerService
{
    public async Task<HsvSummaryDto> AnalyzeFileAsync(string filePath)
    {
        await using var stream = File.OpenRead(filePath);
        return await AnalyzeStreamAsync(stream);
    }

    public Task<HsvSummaryDto> AnalyzeStreamAsync(Stream imageStream) => Task.Run(() =>
    {
        using var original = SKBitmap.Decode(imageStream)
            ?? throw new InvalidOperationException("No se pudo decodificar la imagen.");

        const int maxSide = 256;
        var scale = Math.Min(1.0, (double)maxSide / Math.Max(original.Width, original.Height));
        var w = Math.Max(16, (int)Math.Round(original.Width * scale));
        var h = Math.Max(16, (int)Math.Round(original.Height * scale));

        using var resized = original.Width > maxSide || original.Height > maxSide
            ? original.Resize(new SKImageInfo(w, h), new SKSamplingOptions(SKFilterMode.Linear)) ?? original.Copy()
            : original.Copy();

        var total = 0;
        double sumSin = 0, sumCos = 0, sumS = 0, sumV = 0;
        var green = 0;
        var yellow = 0;
        var brown = 0;
        var dark = 0;
        var hist = new int[12];

        var step = Math.Max(1, (resized.Width * resized.Height) / 4096);
        var idx = 0;
        for (var y = 0; y < resized.Height; y++)
        {
            for (var x = 0; x < resized.Width; x++)
            {
                if (idx++ % step != 0) continue;
                var c = resized.GetPixel(x, y);
                if (c.Alpha < 128) continue;

                c.ToHsv(out var hue, out var sat, out var val);
                var rad = hue * Math.PI / 180.0;
                sumSin += Math.Sin(rad);
                sumCos += Math.Cos(rad);
                sumS += sat;
                sumV += val;
                total++;

                hist[Math.Clamp((int)(hue / 30f), 0, 11)]++;

                if (val < 25f) dark++;
                else if (hue >= 70f && hue <= 170f && sat >= 15f) green++;
                else if (hue >= 40f && hue < 70f && sat >= 18f) yellow++;
                else if (hue >= 10f && hue < 40f && sat >= 18f) brown++;
            }
        }

        if (total == 0)
            return new HsvSummaryDto();

        var meanHue = (Math.Atan2(sumSin, sumCos) * 180.0 / Math.PI + 360.0) % 360.0;
        static double R1(double v) => Math.Round(v, 1);

        return new HsvSummaryDto
        {
            MeanHue = R1(meanHue),
            MeanSaturation = R1(sumS / total),
            MeanValue = R1(sumV / total),
            GreenPct = R1((double)green / total * 100.0),
            YellowPct = R1((double)yellow / total * 100.0),
            BrownPct = R1((double)brown / total * 100.0),
            DarkSpotsPct = R1((double)dark / total * 100.0),
            HueHistogram = hist.ToList(),
            SampledPixels = total
        };
    });

    /// <summary>Genera una hoja PNG de prueba (verde + borde clorótico + manchas marrones) para probar SkiaSharp en escritorio.</summary>
    public Task<string> CreateSampleLeafPngAsync() => Task.Run(() =>
    {
        var path = Path.Combine(FileSystem.CacheDirectory, "oplenty_sample_leaf.png");
        using var surface = SKSurface.Create(new SKImageInfo(320, 220));
        var canvas = surface.Canvas;
        canvas.Clear(new SKColor(215, 224, 211));

        using var stemPaint = new SKPaint { Color = new SKColor(83, 122, 55), StrokeWidth = 10, IsAntialias = true, StrokeCap = SKStrokeCap.Round };
        canvas.DrawLine(40, 175, 115, 125, stemPaint);

        using var leafPath = new SKPath();
        leafPath.MoveTo(100, 125);
        leafPath.CubicTo(120, 40, 210, 25, 280, 62);
        leafPath.CubicTo(265, 150, 200, 190, 100, 125);
        leafPath.Close();

        using var leafPaint = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateLinearGradient(
                new SKPoint(100, 60), new SKPoint(275, 165),
                [new SKColor(69, 139, 59), new SKColor(102, 165, 58), new SKColor(217, 189, 56)],
                null, SKShaderTileMode.Clamp)
        };
        canvas.DrawPath(leafPath, leafPaint);

        using var yellowPaint = new SKPaint { Color = new SKColor(217, 189, 56), IsAntialias = true };
        canvas.DrawOval(232, 95, 28, 16, yellowPaint);
        canvas.DrawOval(185, 150, 32, 10, yellowPaint);

        using var brownPaint = new SKPaint { Color = new SKColor(125, 76, 38), IsAntialias = true };
        canvas.DrawOval(226, 86, 12, 8, brownPaint);
        canvas.DrawOval(198, 122, 9, 6, brownPaint);
        canvas.DrawCircle(245, 112, 6, brownPaint);

        using var veinPaint = new SKPaint { Color = new SKColor(47, 106, 41), StrokeWidth = 2.5f, IsAntialias = true, Style = SKPaintStyle.Stroke };
        canvas.DrawLine(104, 125, 272, 66, veinPaint);
        canvas.DrawLine(155, 106, 175, 68, veinPaint);
        canvas.DrawLine(190, 94, 212, 60, veinPaint);
        canvas.DrawLine(155, 106, 182, 140, veinPaint);

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 90);
        using var fs = File.OpenWrite(path);
        data.SaveTo(fs);
        return path;
    });
}
