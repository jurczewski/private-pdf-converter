using Awazira.Pdf.Document;
using Awazira.Pdf.Imaging;
using PrivatePdfConverter.Commands;

namespace PrivatePdfConverter.Tests.UnitTests;

public sealed class AddLogoToPdfUnitTests
{
    [Theory]
    [InlineData("top-left")]
    [InlineData("top-right")]
    [InlineData("bottom-left")]
    [InlineData("bottom-right")]
    public void CalculatePosition_ShouldBehaveCorrectly(string position)
    {
        // Arrange
        var filename = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.pdf");
        using (var pdfDoc = PdfDocument.Create())
        {
            pdfDoc.Pages.Add(PdfPageSize.A4);
            var logo = PdfImages.Load(File.ReadAllBytes("../../../../../assets/logo.jpeg"));
            // Act
            var (x, y) = AddLogoToPdf.CalculatePosition(pdfDoc.Pages[0].MediaBox, position, logo.Width, logo.Height);

            // Assert
            switch (position)
            {
                case "top-left":
                    x.Should().Be(0);
                    y.Should().NotBe(0);
                    break;
                case "top-right":
                    x.Should().NotBe(0);
                    y.Should().NotBe(0);
                    break;
                case "bottom-left":
                    x.Should().Be(0);
                    y.Should().Be(0);
                    break;
                case "bottom-right":
                    x.Should().NotBe(0);
                    y.Should().Be(0);
                    break;
            }
        }

        if (File.Exists(filename))
        {
            File.Delete(filename);
        }
    }
}
