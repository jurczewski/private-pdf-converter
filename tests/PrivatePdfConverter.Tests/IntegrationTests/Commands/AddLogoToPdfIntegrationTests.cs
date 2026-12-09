using ImageMagick;
using Awazira.Pdf;
using Awazira.Pdf.Extract;
using Awazira.Pdf.Layout;

namespace PrivatePdfConverter.Tests.IntegrationTests.Commands;

public sealed class AddLogoToPdfIntegrationTests
{
    [Fact]
    public void ShouldAddLogoToPdf_WithExplicitScaleAndOpacity()
    {
        var inputPdfPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        var logoPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");
        var outputName = Guid.NewGuid().ToString("N");
        var outputPdfPath = Path.Combine(Path.GetDirectoryName(inputPdfPath)!, outputName + ".pdf");

        try
        {
            CreateSamplePdf(inputPdfPath);
            CreateLogoImage(logoPath);

            var result = CliTestHelper.Run(
                "logo",
                "--path", inputPdfPath,
                "--logo-path", logoPath,
                "--position", "top-left",
                "--scale", "25",
                "--opacity", "50",
                "--output", outputName);

            result.ExitCode.Should().Be(0, $"stderr: {result.StandardError}\nstdout: {result.StandardOutput}");
            File.Exists(outputPdfPath).Should().BeTrue();

            using var pdf = PdfFile.Open(outputPdfPath);
            var images = new PdfExtractor(pdf).GetPage(0).Images;
            images.Should().NotBeEmpty("because the logo should be embedded even when scale and opacity are specified");
        }
        finally
        {
            if (File.Exists(inputPdfPath)) File.Delete(inputPdfPath);
            if (File.Exists(logoPath)) File.Delete(logoPath);
            if (File.Exists(outputPdfPath)) File.Delete(outputPdfPath);
        }
    }

    [Fact]
    public void ShouldAddLogoToPdf_WhenAllOptionalsAreOmitted()
    {
        var inputPdfPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        var logoPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");
        var outputPdfPath = Path.Combine(
            Path.GetDirectoryName(inputPdfPath)!,
            Path.GetFileNameWithoutExtension(inputPdfPath) + "_export.pdf");

        try
        {
            CreateSamplePdf(inputPdfPath);
            CreateLogoImage(logoPath);

            var result = CliTestHelper.Run(
                "logo",
                "--path", inputPdfPath,
                "--logo-path", logoPath,
                "--position", "top-left");

            result.ExitCode.Should().Be(0, $"stderr: {result.StandardError}\nstdout: {result.StandardOutput}");
            File.Exists(outputPdfPath).Should().BeTrue();

            using var pdf = PdfFile.Open(outputPdfPath);
            var images = new PdfExtractor(pdf).GetPage(0).Images;
            images.Should().NotBeEmpty("because the logo should be embedded as an XObject in the PDF");
        }
        finally
        {
            if (File.Exists(inputPdfPath)) File.Delete(inputPdfPath);
            if (File.Exists(logoPath)) File.Delete(logoPath);
            if (File.Exists(outputPdfPath)) File.Delete(outputPdfPath);
        }
    }

    private static void CreateSamplePdf(string filePath)
    {
        Pdf.Compose(doc => doc.Flow(f => f.Text("Sample PDF for logo test."))).Save(filePath);
    }

    private static void CreateLogoImage(string filePath)
    {
        using var image = new MagickImage(MagickColors.Red, 100, 100);
        image.Write(filePath);
    }
}
