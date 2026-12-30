using System.Text;
using MedicBook.Model.Exceptions;
using MedicBook.Services.Files;

namespace MediBook.Tests;

/// <summary>AC T-062: "Unit test: .exe preimenovan u .pdf se odbija".</summary>
public class FileValidatorTests
{
    [Fact]
    public void Pdf_IsAccepted()
    {
        var pdf = Encoding.ASCII.GetBytes("%PDF-1.4 ...");

        Assert.Equal("application/pdf", FileValidator.ValidateDocument(pdf));
    }

    [Fact]
    public void Png_IsAccepted()
    {
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];

        Assert.Equal("image/png", FileValidator.ValidateDocument(png));
    }

    [Fact]
    public void ExeRenamedToPdf_IsRejected()
    {
        // Svaki Windows .exe pocinje s "MZ"; ime fajla validator uopste ne gleda.
        var exe = Encoding.ASCII.GetBytes("MZ\x90\x00 ovo je izvrsni fajl");

        var ex = Assert.Throws<RequestValidationException>(() => FileValidator.ValidateDocument(exe));
        Assert.True(ex.Errors.ContainsKey("file"));
    }

    [Fact]
    public void EmptyFile_IsRejected()
    {
        Assert.Throws<RequestValidationException>(() => FileValidator.ValidateDocument([]));
    }

    [Fact]
    public void FileOver10Mb_IsRejected()
    {
        var big = new byte[FileValidator.MaxDocumentBytes + 1];
        Encoding.ASCII.GetBytes("%PDF").CopyTo(big, 0);

        Assert.Throws<RequestValidationException>(() => FileValidator.ValidateDocument(big));
    }

    [Fact]
    public void Pdf_IsRejectedAsImage()
    {
        var pdf = Encoding.ASCII.GetBytes("%PDF-1.4 ...");

        Assert.Throws<RequestValidationException>(() => FileValidator.ValidateImage(pdf));
    }
}