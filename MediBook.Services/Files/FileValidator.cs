using MediBook.Model.Exceptions;

namespace MediBook.Services.Files;

/// <summary>
/// Provjera fajlova po stvarnom sadrzaju (magic bytes), a ne po ekstenziji ili Content-Type-u
/// koji salje klijent: oboje se lako lazira. Prosiruje se za PDF u E6 (T-062).
/// </summary>
public static class FileValidator
{
    public const int MaxImageBytes = 2 * 1024 * 1024; // 2 MB
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Provjerava sliku i vraca njen stvarni Content-Type.</summary>
    public static string ValidateImage(byte[] data)
    {
        if (data.Length == 0)
        {
            throw new RequestValidationException("file", "Fajl je prazan.");
        }
        if (data.Length > MaxImageBytes)
        {
            throw new RequestValidationException("file", "Slika može imati najviše 2 MB.");
        }
        if (StartsWith(data, JpegSignature))
        {
            return "image/jpeg";
        }
        if (StartsWith(data, PngSignature))
        {
            return "image/png";
        }

        throw new RequestValidationException("file", "Dozvoljene su samo JPEG i PNG slike.");
    }

    private static bool StartsWith(byte[] data, byte[] signature) =>
        data.Length >= signature.Length && data.AsSpan(0, signature.Length).SequenceEqual(signature);
}

public record FileContent(byte[] Data, string ContentType);