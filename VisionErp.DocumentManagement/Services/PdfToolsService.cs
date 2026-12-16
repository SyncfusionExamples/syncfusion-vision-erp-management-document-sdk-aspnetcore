using Syncfusion.Pdf;
using Syncfusion.Pdf.Parsing;
using VisionErp.DocumentManagement.Models;

namespace VisionErp.DocumentManagement.Services;

public interface IPdfToolsService
{
    PdfTextResult ExtractText(string fileName, Stream pdf);
    byte[] Merge(IReadOnlyList<Stream> pdfs);
}

/// <summary>PDF text extraction and merging with the Syncfusion PDF library.</summary>
public class PdfToolsService : IPdfToolsService
{
    public PdfTextResult ExtractText(string fileName, Stream pdf)
    {
        using var document = new PdfLoadedDocument(pdf);
        var pages = new List<PdfPageText>();
        for (int i = 0; i < document.Pages.Count; i++)
            pages.Add(new PdfPageText(i + 1, ExtractPageText(document.Pages[i])));
        return new PdfTextResult(fileName, pages.Count, pages);
    }

    private static string ExtractPageText(PdfPageBase page)
    {
        try
        {
            return page.ExtractText().Trim();
        }
        catch (NullReferenceException)
        {
            // The library throws on pages with no text resources (for example image-only pages).
            return "";
        }
    }

    public byte[] Merge(IReadOnlyList<Stream> pdfs)
    {
        var sources = new List<PdfLoadedDocument>();
        try
        {
            foreach (var stream in pdfs)
                sources.Add(new PdfLoadedDocument(stream));

            using var merged = new PdfDocument();
            PdfDocumentBase.Merge(merged, sources.Cast<object>().ToArray());

            using var output = new MemoryStream();
            merged.Save(output);
            return output.ToArray();
        }
        finally
        {
            foreach (var source in sources) source.Close(true);
        }
    }
}
