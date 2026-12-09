using Awazira.Pdf;
using Awazira.Pdf.Document;
using Awazira.Pdf.Layout;

namespace PrivatePdfConverter.Tests.IntegrationTests.Commands;

public sealed class MergePdfIntegrationTests
{
    [Fact]
    public void ShouldCreateMergedPdf_FromPdfsInDirectory()
    {
        var inputDirPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(inputDirPath);
        const string outputName = "merged";
        var outputPdfPath = Path.Combine(inputDirPath, outputName + ".pdf");

        try
        {
            foreach (var pdfName in new[] { "pdf1.pdf", "pdf2.pdf", "pdf3.pdf" })
            {
                Pdf.Compose(doc => doc.Flow(f => f.Text(pdfName))).Save(Path.Combine(inputDirPath, pdfName));
            }

            var result = CliTestHelper.Run("merge", "--path", inputDirPath, "--output", outputName);

            result.ExitCode.Should().Be(0, $"stderr: {result.StandardError}\nstdout: {result.StandardOutput}");
            File.Exists(outputPdfPath).Should().BeTrue();

            using var mergedPdf = PdfDocument.Open(outputPdfPath);
            mergedPdf.Pages.Count.Should().Be(3);
        }
        finally
        {
            if (Directory.Exists(inputDirPath)) Directory.Delete(inputDirPath, true);
        }
    }
}
