using System.Globalization;
using Syncfusion.DocIO;
using Syncfusion.DocIO.DLS;
using Syncfusion.DocIORenderer;
using Syncfusion.Drawing;
using Syncfusion.Pdf;
using VisionErp.DocumentManagement.Models;

namespace VisionErp.DocumentManagement.Services;

public interface IWordDocumentService
{
    byte[] GenerateWord(PurchaseOrder order);
    byte[] GeneratePdf(PurchaseOrder order);
}

/// <summary>Builds the purchase order as .docx with DocIO and converts it to PDF with DocIO + PDF.</summary>
public class WordDocumentService : IWordDocumentService
{
    private static readonly Color Brand = Color.FromArgb(255, 31, 78, 121);
    private static readonly Color HeaderText = Color.FromArgb(255, 255, 255, 255);
    private static readonly Color Zebra = Color.FromArgb(255, 242, 246, 250);

    public byte[] GenerateWord(PurchaseOrder order)
    {
        using var document = Build(order);
        using var output = new MemoryStream();
        document.Save(output, FormatType.Docx);
        return output.ToArray();
    }

    public byte[] GeneratePdf(PurchaseOrder order)
    {
        // Round-trip through the .docx so the PDF is exactly the downloadable Word file.
        using var docx = new MemoryStream(GenerateWord(order));
        using var document = new WordDocument(docx, FormatType.Docx);
        using var renderer = new DocIORenderer();
        using var pdf = renderer.ConvertToPDF(document);
        using var output = new MemoryStream();
        pdf.Save(output);
        return output.ToArray();
    }

    private static WordDocument Build(PurchaseOrder order)
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        string Money(decimal v) => v.ToString("C", culture);

        var document = new WordDocument();
        IWSection section = document.AddSection();
        section.PageSetup.Margins.All = 54;

        IWParagraph title = section.AddParagraph();
        IWTextRange titleText = title.AppendText("PURCHASE ORDER");
        titleText.CharacterFormat.FontName = "Calibri";
        titleText.CharacterFormat.FontSize = 26;
        titleText.CharacterFormat.Bold = true;
        titleText.CharacterFormat.TextColor = Brand;

        IWParagraph sub = section.AddParagraph();
        IWTextRange subText = sub.AppendText("Vision ERP Document Management");
        subText.CharacterFormat.FontName = "Calibri";
        subText.CharacterFormat.FontSize = 12;
        subText.CharacterFormat.TextColor = Color.FromArgb(255, 89, 89, 89);
        sub.ParagraphFormat.AfterSpacing = 18;

        // Order and customer details
        IWTable info = section.AddTable();
        info.ResetCells(5, 2);
        info.TableFormat.Borders.BorderType = BorderStyle.None;
        info.TableFormat.Paddings.All = 4;
        var rows = new (string Label, string Value)[]
        {
            ("PO Number", order.PoNumber),
            ("Order Date", order.OrderDate.ToString("MMMM d, yyyy", culture)),
            ("Customer", order.Customer.Name),
            ("Contact", order.Customer.Contact),
            ("Address", order.Customer.Address),
        };
        for (int i = 0; i < rows.Length; i++)
        {
            info[i, 0].Width = 100;
            info[i, 1].Width = 400;
            Write(info[i, 0].AddParagraph(), rows[i].Label, bold: true);
            Write(info[i, 1].AddParagraph(), rows[i].Value);
        }

        section.AddParagraph().ParagraphFormat.AfterSpacing = 12;

        // Line items
        IWTable table = section.AddTable();
        table.ResetCells(order.Items.Count + 2, 4);
        table.TableFormat.Borders.BorderType = BorderStyle.Single;
        table.TableFormat.Borders.Color = Color.FromArgb(255, 191, 191, 191);
        table.TableFormat.Paddings.All = 5;

        string[] headers = { "Product", "Quantity", "Unit Price", "Line Total" };
        float[] widths = { 220, 70, 100, 110 };
        for (int c = 0; c < headers.Length; c++)
        {
            table[0, c].Width = widths[c];
            table[0, c].CellFormat.BackColor = Brand;
            Write(table[0, c].AddParagraph(), headers[c], bold: true, color: HeaderText, right: c > 0);
        }

        for (int r = 0; r < order.Items.Count; r++)
        {
            var item = order.Items[r];
            string[] values = { item.Product, item.Quantity.ToString(culture), Money(item.UnitPrice), Money(item.LineTotal) };
            for (int c = 0; c < values.Length; c++)
            {
                var cell = table[r + 1, c];
                cell.Width = widths[c];
                if (r % 2 == 1) cell.CellFormat.BackColor = Zebra;
                Write(cell.AddParagraph(), values[c], right: c > 0);
            }
        }

        int last = order.Items.Count + 1;
        table.ApplyHorizontalMerge(last, 0, 2);
        Write(table[last, 0].AddParagraph(), "Total", bold: true, right: true);
        table[last, 3].Width = widths[3];
        Write(table[last, 3].AddParagraph(), Money(order.Total), bold: true, right: true);
        table[last, 0].CellFormat.BackColor = Zebra;
        table[last, 3].CellFormat.BackColor = Zebra;

        IWParagraph footer = section.AddParagraph();
        footer.ParagraphFormat.BeforeSpacing = 24;
        IWTextRange footerText = footer.AppendText(
            $"Generated on {DateTime.Now.ToString("MMMM d, yyyy", culture)} by Vision ERP using Syncfusion DocIO.");
        footerText.CharacterFormat.FontSize = 9;
        footerText.CharacterFormat.Italic = true;
        footerText.CharacterFormat.TextColor = Color.FromArgb(255, 127, 127, 127);

        return document;
    }

    private static void Write(IWParagraph paragraph, string text, bool bold = false, Color? color = null, bool right = false)
    {
        IWTextRange range = paragraph.AppendText(text);
        range.CharacterFormat.FontName = "Calibri";
        range.CharacterFormat.FontSize = 11;
        range.CharacterFormat.Bold = bold;
        if (color is Color c) range.CharacterFormat.TextColor = c;
        if (right) paragraph.ParagraphFormat.HorizontalAlignment = HorizontalAlignment.Right;
    }
}
