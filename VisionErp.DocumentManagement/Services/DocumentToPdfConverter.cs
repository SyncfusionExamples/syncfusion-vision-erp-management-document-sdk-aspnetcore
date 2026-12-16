using Syncfusion.DocIO;
using Syncfusion.DocIO.DLS;
using Syncfusion.DocIORenderer;
using Syncfusion.Pdf;
using Syncfusion.Pdf.Graphics;
using Syncfusion.XlsIO;
using Syncfusion.XlsIORenderer;

namespace VisionErp.DocumentManagement.Services;

public interface IDocumentToPdfConverter
{
    /// <summary>Converts a DOC, DOCX, XLSX, JPG or PNG file to PDF. PDFs are returned as they are.</summary>
    byte[] ConvertToPdf(string extension, Stream content);
}

public class DocumentToPdfConverter : IDocumentToPdfConverter
{
    public byte[] ConvertToPdf(string extension, Stream content)
    {
        switch (extension.ToLowerInvariant())
        {
            case ".pdf":
                return ReadAll(content);
            case ".doc":
            case ".docx":
                return FromWord(content);
            case ".xlsx":
                return FromExcel(content);
            case ".jpg":
            case ".jpeg":
            case ".png":
                return FromImage(content);
            default:
                throw new NotSupportedException($"Unsupported file type '{extension}'.");
        }
    }

    private static byte[] FromWord(Stream content)
    {
        using var document = new WordDocument(content, FormatType.Automatic);
        using var renderer = new DocIORenderer();
        using var pdf = renderer.ConvertToPDF(document);
        return Save(pdf);
    }

    private static byte[] FromExcel(Stream content)
    {
        using var engine = new ExcelEngine();
        IWorkbook workbook = engine.Excel.Workbooks.Open(content);
        var renderer = new XlsIORenderer();
        var settings = new XlsIORendererSettings { IsConvertBlankPage = false };
        using var pdf = renderer.ConvertToPDF(workbook, settings);
        workbook.Close();
        return Save(pdf);
    }

    private static byte[] FromImage(Stream content)
    {
        var image = new PdfBitmap(content);
        using var pdf = new PdfDocument();
        pdf.PageSettings.Margins.All = 24;
        pdf.PageSettings.Orientation = image.Width > image.Height
            ? PdfPageOrientation.Landscape
            : PdfPageOrientation.Portrait;
        PdfPage page = pdf.Pages.Add();

        var area = page.GetClientSize();
        float scale = Math.Min(1f, Math.Min(area.Width / image.Width, area.Height / image.Height));
        page.Graphics.DrawImage(image, 0, 0, image.Width * scale, image.Height * scale);
        return Save(pdf);
    }

    private static byte[] Save(PdfDocument pdf)
    {
        using var output = new MemoryStream();
        pdf.Save(output);
        return output.ToArray();
    }

    private static byte[] ReadAll(Stream content)
    {
        using var copy = new MemoryStream();
        content.CopyTo(copy);
        return copy.ToArray();
    }
}
