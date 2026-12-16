namespace VisionErp.DocumentManagement.Services;

public static class PdfUploadValidator
{
    public const long MaxFileBytes = 20 * 1024 * 1024;

    /// <summary>Returns an error message, or null when the upload looks like a usable PDF.</summary>
    public static string? Validate(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return "Please choose a PDF file.";
        if (file.Length > MaxFileBytes)
            return $"'{Path.GetFileName(file.FileName)}' is larger than {MaxFileBytes / 1024 / 1024} MB.";
        if (!string.Equals(Path.GetExtension(file.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
            return $"'{Path.GetFileName(file.FileName)}' is not a PDF file.";

        using var stream = file.OpenReadStream();
        if (!HasPdfHeader(stream))
            return $"'{Path.GetFileName(file.FileName)}' is not a valid PDF.";
        return null;
    }

    // The PDF specification allows other bytes before "%PDF-" as long as it is within the first 1024 bytes.
    private static bool HasPdfHeader(Stream stream)
    {
        var buffer = new byte[1024];
        int read = 0, n;
        while (read < buffer.Length && (n = stream.Read(buffer, read, buffer.Length - read)) > 0)
            read += n;
        return buffer.AsSpan(0, read).IndexOf("%PDF-"u8) >= 0;
    }

    private static readonly Dictionary<string, byte[][]> MergeSignatures = new()
    {
        [".docx"] = new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } },
        [".xlsx"] = new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } },
        [".doc"] = new[] { new byte[] { 0xD0, 0xCF, 0x11, 0xE0 } },
        [".jpg"] = new[] { new byte[] { 0xFF, 0xD8, 0xFF } },
        [".jpeg"] = new[] { new byte[] { 0xFF, 0xD8, 0xFF } },
        [".png"] = new[] { new byte[] { 0x89, 0x50, 0x4E, 0x47 } },
    };

    public const string MergeFormats = "DOC, DOCX, PDF, XLSX, JPG and PNG";

    /// <summary>Checks size, extension and file signature for the merge feature. Returns an error message, or null when valid.</summary>
    public static string? ValidateForMerge(IFormFile? file, out string extension)
    {
        extension = "";
        if (file is null || file.Length == 0)
            return "One of the files is empty.";
        var name = Path.GetFileName(file.FileName);
        if (file.Length > MaxFileBytes)
            return $"'{name}' is larger than {MaxFileBytes / 1024 / 1024} MB.";

        extension = Path.GetExtension(name).ToLowerInvariant();
        using var stream = file.OpenReadStream();
        bool valid;
        if (extension == ".pdf")
        {
            valid = HasPdfHeader(stream);
        }
        else if (MergeSignatures.TryGetValue(extension, out var signatures))
        {
            var header = new byte[8];
            var read = stream.Read(header, 0, header.Length);
            valid = signatures.Any(s => read >= s.Length && header.AsSpan(0, s.Length).SequenceEqual(s));
        }
        else
        {
            return $"'{name}' is not supported. Use {MergeFormats} files.";
        }
        if (!valid)
            return $"'{name}' does not look like a valid {extension.TrimStart('.').ToUpperInvariant()} file.";
        return null;
    }
}
