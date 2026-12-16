using Syncfusion.Drawing;
using Syncfusion.XlsIO;
using VisionErp.DocumentManagement.Models;

namespace VisionErp.DocumentManagement.Services;

public interface IExcelReportService
{
    byte[] Generate(PurchaseOrder order);
}

/// <summary>Exports purchase order details to .xlsx with XlsIO.</summary>
public class ExcelReportService : IExcelReportService
{
    public byte[] Generate(PurchaseOrder order)
    {
        using var excelEngine = new ExcelEngine();
        IApplication application = excelEngine.Excel;
        application.DefaultVersion = ExcelVersion.Xlsx;
        IWorkbook workbook = application.Workbooks.Create(1);
        IWorksheet sheet = workbook.Worksheets[0];
        sheet.Name = "Purchase Order";
        sheet.IsGridLinesVisible = false;

        sheet["A1"].Text = "Purchase Order";
        sheet["A1"].CellStyle.Font.Size = 20;
        sheet["A1"].CellStyle.Font.Bold = true;
        sheet["A1"].CellStyle.Font.Color = ExcelKnownColors.Dark_blue;

        var details = new (string Label, string Value)[]
        {
            ("PO Number", order.PoNumber),
            ("Order Date", order.OrderDate.ToString("yyyy-MM-dd")),
            ("Customer", order.Customer.Name),
            ("Contact", order.Customer.Contact),
            ("Address", order.Customer.Address),
        };
        for (int i = 0; i < details.Length; i++)
        {
            int row = 3 + i;
            sheet[row, 1].Text = details[i].Label;
            sheet[row, 1].CellStyle.Font.Bold = true;
            sheet[row, 2].Text = details[i].Value;
        }

        int headerRow = 9;
        string[] headers = { "Product", "Quantity", "Unit Price", "Line Total" };
        for (int c = 0; c < headers.Length; c++)
            sheet[headerRow, c + 1].Text = headers[c];

        IRange header = sheet.Range[headerRow, 1, headerRow, 4];
        header.CellStyle.Font.Bold = true;
        header.CellStyle.Font.Color = ExcelKnownColors.White;
        header.CellStyle.ColorIndex = ExcelKnownColors.Dark_blue;
        header.CellStyle.HorizontalAlignment = ExcelHAlign.HAlignCenter;

        int row0 = headerRow + 1;
        for (int i = 0; i < order.Items.Count; i++)
        {
            int r = row0 + i;
            var item = order.Items[i];
            sheet[r, 1].Text = item.Product;
            sheet[r, 2].Number = item.Quantity;
            sheet[r, 3].Number = (double)item.UnitPrice;
            sheet[r, 4].Formula = $"B{r}*C{r}";
        }

        int totalRow = row0 + order.Items.Count;
        sheet[totalRow, 1].Text = "Total";
        sheet[totalRow, 4].Formula = $"SUM(D{row0}:D{totalRow - 1})";
        IRange total = sheet.Range[totalRow, 1, totalRow, 4];
        total.CellStyle.Font.Bold = true;
        total.BorderAround(ExcelLineStyle.Thin);

        sheet.Range[row0, 3, totalRow, 4].NumberFormat = "$#,##0.00";
        IRange body = sheet.Range[headerRow, 1, totalRow, 4];
        body.BorderInside(ExcelLineStyle.Thin);
        body.BorderAround(ExcelLineStyle.Thin);

        sheet.UsedRange.AutofitColumns();
        sheet.SetColumnWidth(1, 22);
        sheet.SetColumnWidth(2, 40);

        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return output.ToArray();
    }
}
