namespace VisionErp.DocumentManagement.Models;

public record PdfPageText(int Page, string Text);

public record PdfTextResult(string FileName, int PageCount, IReadOnlyList<PdfPageText> Pages);
