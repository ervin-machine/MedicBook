using MedicBook.Model.Exceptions;

namespace MediBook.Services.Files;

/// <summary>
/// Provjera fajlova po stvarnom sadrzaju (magic bytes), a ne po ekstenziji ili Content-Type-u klijenta.
/// </summary>
public static class FileValidator
{
    public const int MaxImageBytes = 2 * 1024 * 1024;       // 2 MB  (T-044)
    public const int MaxDocumentBytes = 10 * 1024 * 1024;   // 10 MB (T-062)

    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] PdfSignature = [0x25, 0x50, 0x44, 0x46];   // "%PDF"

    /// <summary>Slika (JPEG, PNG) do 2 MB. Vraca stvarni Content-Type.</summary>
    public static string ValidateImage(byte[] data) =>
        Validate(data, MaxImageBytes, "Slika može imati najviše 2 MB.",
                 allowPdf: false, "Dozvoljene su samo JPEG i PNG slike.");

    /// <summary>Dokument (PDF, JPEG, PNG) do 10 MB. Vraca stvarni Content-Type.</summary>
    public static string ValidateDocument(byte[] data) =>
        Validate(data, MaxDocumentBytes, "Dokument može imati najviše 10 MB.",
                 allowPdf: true, "Dozvoljeni su samo PDF, JPEG i PNG fajlovi.");

    private static string Validate(byte[] data, int maxBytes, string tooLargeMessage, bool allowPdf, string wrongTypeMessage)
    {
        if (data.Length == 0)
        {
            throw new RequestValidationException("file", "Fajl je prazan.");
        }
        if (data.Length > maxBytes)
        {
            throw new RequestValidationException("file", tooLargeMessage);
        }
        if (StartsWith(data, JpegSignature))
        {
            return "image/jpeg";
        }
        if (StartsWith(data, PngSignature))
        {
            return "image/png";
        }
        if (allowPdf && StartsWith(data, PdfSignature))
        {
            return "application/pdf";
        }

        throw new RequestValidationException("file", wrongTypeMessage);
    }

    private static bool StartsWith(byte[] data, byte[] signature) =>
        data.Length >= signature.Length && data.AsSpan(0, signature.Length).SequenceEqual(signature);
}

/// <summary>Fajl spreman za slanje klijentu. FileName je opcion (slika doktora ga nema).</summary>
public record FileContent(byte[] Data, string ContentType, string? FileName = null);