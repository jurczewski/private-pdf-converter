using Awazira.Pdf;
using Awazira.Pdf.Document;
using Awazira.Pdf.Layout;

namespace PrivatePdfConverter.Tests.IntegrationTests.Commands;

public sealed class EncryptPdfIntegrationTests
{
    [Fact]
    public void ShouldCreatePasswordProtectedPdf_WhenOutputIsOmitted()
    {
        var inputPdfPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        const string password = "test-password-123";
        var outputPdfPath = Path.Combine(
            Path.GetDirectoryName(inputPdfPath)!,
            Path.GetFileNameWithoutExtension(inputPdfPath) + "_export.pdf");

        try
        {
            CreateSamplePdf(inputPdfPath);

            var result = CliTestHelper.Run(
                "encrypt",
                "--path", inputPdfPath,
                "--password", password);

            result.ExitCode.Should().Be(0, $"stderr: {result.StandardError}\nstdout: {result.StandardOutput}");
            File.Exists(outputPdfPath).Should().BeTrue();

            var openWithCorrectPassword = () =>
            {
                using var pdf = PdfDocument.Open(outputPdfPath, new PdfOpenOptions { Password = password });
            };
            openWithCorrectPassword.Should().NotThrow();
        }
        finally
        {
            if (File.Exists(inputPdfPath)) File.Delete(inputPdfPath);
            if (File.Exists(outputPdfPath)) File.Delete(outputPdfPath);
        }
    }

    private static void CreateSamplePdf(string filePath)
    {
        Pdf.Compose(doc => doc.Flow(f => f.Text("Sample PDF for encryption test."))).Save(filePath);
    }
}
