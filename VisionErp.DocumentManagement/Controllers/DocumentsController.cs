using Microsoft.AspNetCore.Mvc;
using VisionErp.DocumentManagement.Services;

namespace VisionErp.DocumentManagement.Controllers;

[Route("documents")]
public class DocumentsController : Controller
{
    private const string WordType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    private const string ExcelType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IPurchaseOrderRepository _orders;
    private readonly IWordDocumentService _word;
    private readonly IExcelReportService _excel;

    public DocumentsController(IPurchaseOrderRepository orders, IWordDocumentService word, IExcelReportService excel)
    {
        _orders = orders;
        _word = word;
        _excel = excel;
    }

    [HttpGet("{poNumber}/word")]
    public IActionResult Word(string poNumber) =>
        _orders.Get(poNumber) is { } order
            ? File(_word.GenerateWord(order), WordType, $"{order.PoNumber}.docx")
            : NotFound();

    [HttpGet("{poNumber}/pdf")]
    public IActionResult Pdf(string poNumber) =>
        _orders.Get(poNumber) is { } order
            ? File(_word.GeneratePdf(order), "application/pdf", $"{order.PoNumber}.pdf")
            : NotFound();

    [HttpGet("{poNumber}/excel")]
    public IActionResult Excel(string poNumber) =>
        _orders.Get(poNumber) is { } order
            ? File(_excel.Generate(order), ExcelType, $"{order.PoNumber}.xlsx")
            : NotFound();
}
