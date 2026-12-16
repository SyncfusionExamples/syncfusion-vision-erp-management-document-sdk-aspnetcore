using Microsoft.AspNetCore.Mvc;
using VisionErp.DocumentManagement.Services;

namespace VisionErp.DocumentManagement.Controllers;

[Route("pdf")]
[AutoValidateAntiforgeryToken]
public class PdfController : Controller
{
    private const int MaxMergeFiles = 20;
    private const long MaxMergeRequestBytes = MaxMergeFiles * PdfUploadValidator.MaxFileBytes + 1024 * 1024;

    private readonly IPdfToolsService _pdf;
    private readonly IDocumentToPdfConverter _converter;
    private readonly ILogger<PdfController> _logger;

    public PdfController(IPdfToolsService pdf, IDocumentToPdfConverter converter, ILogger<PdfController> logger)
    {
        _pdf = pdf;
        _converter = converter;
        _logger = logger;
    }

    [HttpPost("extract")]
    public IActionResult Extract(IFormFile file)
    {
        if (PdfUploadValidator.Validate(file) is { } error)
            return BadRequest(new { error });

        try
        {
            using var stream = file.OpenReadStream();
            return Ok(_pdf.ExtractText(Path.GetFileName(file.FileName), stream));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PDF text extraction failed for {File}", file.FileName);
            return BadRequest(new { error = "The PDF could not be read. It may be corrupted or password protected." });
        }
    }

    // Up to 20 files of 20 MB each, so the default 30 MB request limit is too small here.
    [HttpPost("merge")]
    [RequestSizeLimit(MaxMergeRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxMergeRequestBytes)]
    public async Task<IActionResult> Merge(List<IFormFile> files)
    {
        if (files.Count < 2)
            return BadRequest(new { error = "Please choose at least two files to merge." });
        if (files.Count > MaxMergeFiles)
            return BadRequest(new { error = $"You can merge up to {MaxMergeFiles} files at a time." });

        var extensions = new List<string>();
        foreach (var file in files)
        {
            if (PdfUploadValidator.ValidateForMerge(file, out var extension) is { } error)
                return BadRequest(new { error });
            extensions.Add(extension);
        }

        var streams = new List<Stream>();
        try
        {
            // Convert each file to PDF, keeping the order the user chose.
            for (int i = 0; i < files.Count; i++)
            {
                using var source = new MemoryStream();
                await files[i].CopyToAsync(source);
                source.Position = 0;
                try
                {
                    streams.Add(new MemoryStream(_converter.ConvertToPdf(extensions[i], source)));
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Conversion failed for {File}", files[i].FileName);
                    return BadRequest(new { error = $"'{Path.GetFileName(files[i].FileName)}' could not be converted to PDF. It may be corrupted or password protected." });
                }
            }
            return File(_pdf.Merge(streams), "application/pdf", "Merged.pdf");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PDF merge failed");
            return BadRequest(new { error = "The documents could not be merged. One may be corrupted or password protected." });
        }
        finally
        {
            foreach (var s in streams) await s.DisposeAsync();
        }
    }
}
