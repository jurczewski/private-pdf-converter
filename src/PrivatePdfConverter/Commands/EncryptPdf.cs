using Awazira.Pdf.Document;
using Awazira.Pdf.Security;
using Awazira.Pdf.Writing;
using PrivatePdfConverter.Services;
using Serilog;

namespace PrivatePdfConverter.Commands;

public static class EncryptPdf
{
    /// <summary>
    /// Encrypt a PDF file using the provided password.
    /// </summary>
    /// <param name="path">Path to the source PDF file.</param>
    /// <param name="password">Password to apply to the PDF.</param>
    /// <param name="output">Optional output file name (without extension).</param>
    public static void EncryptPdfWithPassword(string path, string password, string? output = null)
    {
        Log.Logger.Information("Read 1 file with name: {FileName}, Full path: '{Path}'", Path.GetFileName(path), path);
        var outputFileName = output.PrepareOutputFileName(path);
        var exportFullPath = Path.Combine(Path.GetDirectoryName(path) ?? string.Empty, outputFileName);

        EncryptPdfFile(path, password, exportFullPath);

        Log.Logger.Information("PDF '{OutputFileName}' created at '{Path}'", outputFileName, exportFullPath);
    }

    private static void EncryptPdfFile(string sourcePath, string password, string exportFullPath)
    {
        using var pdfDocument = PdfDocument.Open(sourcePath);

        // The password opens the file with printing allowed. The owner password is random and never
        // shown, so the printing-only restriction cannot be lifted with the user password.
        var encryption = PdfEncryption.Aes256(
            userPassword: password,
            ownerPassword: null,
            permissions: PdfPermissions.Print | PdfPermissions.PrintHighQuality);

        pdfDocument.Save(exportFullPath, new PdfDocumentSaveOptions
        {
            File = new PdfSaveOptions { Encryption = encryption }
        });
    }
}
