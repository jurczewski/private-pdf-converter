using Awazira.Pdf.Document;
using Awazira.Pdf.Graphics;
using Awazira.Pdf.Imaging;
using ImageMagick;
using PrivatePdfConverter.Services;
using Serilog;

namespace PrivatePdfConverter.Commands;

public static class AddLogoToPdf
{
    /// <summary>
    /// Add a logo/image watermark to every page of the given PDF.
    /// </summary>
    /// <param name="path">Path to the source PDF file.</param>
    /// <param name="logoPath">Path to the logo/image file to stamp.</param>
    /// <param name="position">One of: top-left, top-right, bottom-left, bottom-right.</param>
    /// <param name="scale">Optional scale percentage (e.g. 25 for 25%).</param>
    /// <param name="opacity">Optional opacity percentage (0-100).</param>
    /// <param name="output">Optional output file name (without extension).</param>
    public static void Run(string path, string logoPath, string position, int? scale = null, int? opacity = null, string? output = null)
    {
        if (!File.Exists(path))
        {
            Log.Logger.Error("PDF file '{Path}' does not exist", path);
            return;
        }

        if (!File.Exists(logoPath))
        {
            Log.Logger.Error("Logo image file '{LogoPath}' does not exist", logoPath);
            return;
        }

        using var pdfDoc = OpenPdfAndPrepareExportFile(path, output, out var exportFullPath);

        var logo = LoadImage(logoPath);
        logo = SetScale(logo, scale);
        logo = SetOpacity(logo, opacity);

        var (x, y) = CalculatePosition(pdfDoc.Pages[0].MediaBox, position, logo.Width, logo.Height);
        AddLogoToPages(pdfDoc, logo, x, y);

        pdfDoc.Save(exportFullPath);
        Log.Logger.Information("Created a new pdf at {ExportFullPath}", exportFullPath);
    }

    /// <summary>
    /// The logo to stamp. <see cref="Width"/> and <see cref="Height"/> are in points; one image pixel is one point.
    /// Without an explicit scale the logo is fitted to each page, keeping its aspect ratio.
    /// </summary>
    internal sealed record Logo(PdfImageXObject Image, double Width, double Height, bool AutoScale, double? Opacity);

    private static Logo SetOpacity(Logo logo, int? opacity)
    {
        if (!opacity.HasValue)
        {
            return logo;
        }

        Log.Logger.Information("Opacity: {Opacity}%", opacity);
        return logo with { Opacity = opacity.Value / 100d };
    }

    private static Logo SetScale(Logo logo, int? scaleInPercent)
    {
        if (!scaleInPercent.HasValue)
        {
            return logo with { AutoScale = true };
        }

        var scale = scaleInPercent.Value / 100d;
        var scaled = logo with { Width = logo.Width * scale, Height = logo.Height * scale };
        Log.Logger.Information("Scale: {Scale}%. Scaled dimensions: {ScaledWidth} x {ScaledHeight}",
            scaleInPercent, scaled.Width, scaled.Height);
        return scaled;
    }

    private static Logo LoadImage(string logoPath)
    {
        var bytes = File.ReadAllBytes(logoPath);
        if (PdfImages.DetectFormat(bytes) == ImageFormat.Unknown)
        {
            // Formats without a built-in codec (such as BMP) are converted to PNG first.
            using var image = new MagickImage(bytes);
            bytes = image.ToByteArray(MagickFormat.Png);
        }

        var xObject = PdfImages.Load(bytes);
        Log.Logger.Information("Read logo {Path}, image dimensions: {Width} x {Height}", logoPath, xObject.Width, xObject.Height);
        return new Logo(xObject, xObject.Width, xObject.Height, AutoScale: false, Opacity: null);
    }

    private static PdfDocument OpenPdfAndPrepareExportFile(string path, string? output, out string exportFullPath)
    {
        var outputFileName = output.PrepareOutputFileName(path);
        exportFullPath = Path.Combine(Path.GetDirectoryName(path) ?? string.Empty, outputFileName);

        var pdf = PdfDocument.Open(path);
        Log.Logger.Information("Read a pdf {Path}", path);

        return pdf;
    }

    internal static (double, double) CalculatePosition(PdfRectangle firstPage, string position, double logoWidth, double logoHeight)
    {
        double x, y; // left, bottom

        switch (position.ToLowerInvariant())
        {
            case "top-left":
                x = 0;
                y = firstPage.Height - logoHeight;
                break;
            case "top-right":
                x = firstPage.Width - logoWidth;
                y = firstPage.Height - logoHeight;
                break;
            case "bottom-left":
                x = 0;
                y = 0;
                break;
            case "bottom-right":
                x = firstPage.Width - logoWidth;
                y = 0;
                break;
            default:
                throw new ArgumentException("Invalid position specified.");
        }

        Log.Logger.Information("For '{Position}' calculated position: {LogoWidth} x {LogoHeight}",
            position, Math.Round(x, 1), Math.Round(y, 1));

        return (x, y);
    }

    private static void AddLogoToPages(PdfDocument pdfDoc, Logo logo, double x, double y)
    {
        var numberOfPages = pdfDoc.Pages.Count;
        for (var pageNum = 1; pageNum <= numberOfPages; pageNum++)
        {
            Log.Logger.Information("Adding to page {PageNumber} of {NumberOfPages}", pageNum, numberOfPages);

            var pdfPage = pdfDoc.Pages[pageNum - 1];
            var (width, height) = (logo.Width, logo.Height);
            if (logo.AutoScale)
            {
                var page = pdfPage.MediaBox;
                var fit = Math.Min(page.Width / logo.Width, page.Height / logo.Height);
                (width, height) = (logo.Width * fit, logo.Height * fit);
            }

            // Drawn below the existing page content, like a watermark.
            pdfPage.Underlay(canvas =>
            {
                canvas.SaveState();
                if (logo.Opacity.HasValue)
                {
                    canvas.SetOpacity(logo.Opacity.Value);
                }

                canvas.DrawImage(logo.Image, x, y, width, height);
                canvas.RestoreState();
            });
        }
    }
}
