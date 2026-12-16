# Vision ERP Document Management

## Description and purpose

Vision ERP Document Management is an ASP.NET Core MVC proof of concept (POC) on .NET 8. It shows how the Syncfusion Document SDK handles the document tasks of an ERP application:

- Create a purchase order as a Word file.
- Convert Word, Excel and image files to PDF.
- Export purchase order data to Excel.
- Read text from a PDF.
- Merge several documents into one PDF.

The app has one dashboard with a left navigation panel and a right content panel. The sample purchase order comes from a JSON file, so the app needs no database. The UI uses only Syncfusion components and the Syncfusion `material3` and `material3-dark` themes. A switch in the top bar changes between the light and dark theme.

### Syncfusion packages used

| Package | Used for |
|---|---|
| `Syncfusion.EJ2.AspNet.Core` | UI components: AppBar, Sidebar, ListView, Grid, Button, Uploader, Switch, Toast |
| `Syncfusion.DocIO.Net.Core` | Create and read Word documents |
| `Syncfusion.DocIORenderer.Net.Core` | Convert Word documents to PDF |
| `Syncfusion.Pdf.Net.Core` | Create, read, extract text from and merge PDFs |
| `Syncfusion.XlsIO.Net.Core` | Create and read Excel workbooks |
| `Syncfusion.XlsIORenderer.Net.Core` | Convert Excel workbooks to PDF |

All packages use version 35.2.17.

## Features

### 1. Purchase order dashboard (EJ2 UI)

The **Purchase Order Details** page shows the PO number, customer, product, quantity, unit price and total. A Syncfusion Grid lists the line items. `PurchaseOrderRepository` reads the data from `Data/purchase-order.json`.

```json
{
  "poNumber": "PO-1001",
  "customer": { "name": "ABC Technologies" },
  "items": [ { "product": "Laptop", "quantity": 5, "unitPrice": 800 } ]
}
```

The view binds the line items to the grid with a tag helper:

```cshtml
<ejs-grid id="itemsGrid" dataSource="@Model.Items">
    <e-grid-columns>
        <e-grid-column field="Product" headerText="Product" width="200"></e-grid-column>
        <e-grid-column field="LineTotal" headerText="Line Total" format="C2" textAlign="Right"></e-grid-column>
    </e-grid-columns>
</ejs-grid>
```

### 2. Generate Word (DocIO)

`WordDocumentService.GenerateWord` builds a `.docx` file with a title, a customer details table and a line item table with a total row. The **Generate Word** button calls `GET /documents/PO-1001/word`.

```csharp
var document = new WordDocument();
IWSection section = document.AddSection();

IWTable table = section.AddTable();
table.ResetCells(order.Items.Count + 2, 4);
table[0, 0].CellFormat.BackColor = Brand;
table[0, 0].AddParagraph().AppendText("Product");

document.Save(output, FormatType.Docx);
```

### 3. Convert to PDF (DocIO + PDF)

`WordDocumentService.GeneratePdf` saves the Word file in memory, loads it again, and converts it with `DocIORenderer`. The PDF therefore matches the Word download. The **Generate PDF** button calls `GET /documents/PO-1001/pdf`.

```csharp
using var document = new WordDocument(docx, FormatType.Docx);
using var renderer = new DocIORenderer();
using var pdf = renderer.ConvertToPDF(document);
pdf.Save(output);
```

### 4. Export to Excel (XlsIO)

`ExcelReportService` writes the order details and line items to a worksheet. The line total and the grand total are Excel formulas. The **Export Excel** button calls `GET /documents/PO-1001/excel`.

```csharp
using var excelEngine = new ExcelEngine();
IWorkbook workbook = excelEngine.Excel.Workbooks.Create(1);
IWorksheet sheet = workbook.Worksheets[0];

sheet[row, 4].Formula = $"B{row}*C{row}";
sheet[totalRow, 4].Formula = $"SUM(D{first}:D{last})";

workbook.SaveAs(output);
```

### 5. Extract PDF text (PDF library)

The **PDF Processing** page takes one PDF. `PdfController.Extract` checks the file, and `PdfToolsService.ExtractText` reads the text of each page. The page shows the result in a large text area with a border and a white background.

```csharp
using var document = new PdfLoadedDocument(pdf);
for (int i = 0; i < document.Pages.Count; i++)
    pages.Add(new PdfPageText(i + 1, document.Pages[i].ExtractText().Trim()));
```

Pages that contain only an image have no text. The library throws a `NullReferenceException` for them, so the service catches it and returns an empty string for that page.

### 6. Merge documents (PDF library, DocIO, XlsIO)

The **Merge PDFs** page accepts DOC, DOCX, PDF, XLSX, JPG and PNG files. A Syncfusion Grid shows the order, file name, format and size of each file. The **Move Up**, **Move Down** and **Remove** buttons change the list. The list order is the merge order.

When you click **Merge & Download**, the browser sends the files to `POST /pdf/merge`. `DocumentToPdfConverter` turns each file into a PDF:

| Format | How it becomes a PDF |
|---|---|
| PDF | Used as it is |
| DOC, DOCX | `WordDocument` and `DocIORenderer` |
| XLSX | `IWorkbook` and `XlsIORenderer` |
| JPG, PNG | `PdfBitmap` drawn on a `PdfDocument` page, scaled to fit |

```csharp
case ".xlsx":
    IWorkbook workbook = engine.Excel.Workbooks.Open(content);
    using var pdf = new XlsIORenderer().ConvertToPDF(workbook);
    break;
```

`PdfToolsService.Merge` then joins the PDFs in order, and the browser downloads `Merged.pdf`.

```csharp
using var merged = new PdfDocument();
PdfDocumentBase.Merge(merged, sources.Cast<object>().ToArray());
merged.Save(output);
```

### 7. Navigation and themes (EJ2 UI)

The left panel is a Syncfusion Sidebar with a ListView. Selecting an item shows the matching panel on the right. The choice is kept in the URL (`#po`, `#extract`, `#merge`). A Switch in the AppBar loads `material3.css` or `material3-dark.css` and saves the choice in the browser.

```javascript
document.getElementById('theme-css').href =
    CDN + (dark ? 'material3-dark.css' : 'material3.css');
```

Errors and download results appear in a Syncfusion Toast.

### Upload checks

The server checks every upload before it processes it:

- The extension must be on the allowed list.
- The first bytes of the file must match its format.
- Each file must be 20 MB or smaller, and a merge takes at most 20 files.
- Requests to `/pdf/*` need an antiforgery token.

## Folder structure

```
Document-POC/
├── README.md
├── .gitignore
└── src/
    └── VisionErp.DocumentManagement/
        ├── Program.cs                      App setup, license key, service registration
        ├── VisionErp.DocumentManagement.csproj
        ├── Controllers/
        │   ├── HomeController.cs           Dashboard page
        │   ├── DocumentsController.cs      Word, PDF and Excel downloads
        │   └── PdfController.cs            PDF text extraction and merge
        ├── Services/
        │   ├── PurchaseOrderRepository.cs  Reads the sample JSON
        │   ├── WordDocumentService.cs      DocIO: Word file and PDF conversion
        │   ├── ExcelReportService.cs       XlsIO: Excel report
        │   ├── DocumentToPdfConverter.cs   DOC, DOCX, XLSX, JPG, PNG to PDF
        │   ├── PdfToolsService.cs          PDF text extraction and merge
        │   └── PdfUploadValidator.cs       Upload checks
        ├── Models/                         PurchaseOrder and PDF result types
        ├── Data/purchase-order.json        Sample purchase order
        ├── Views/
        │   ├── Home/Index.cshtml           The three dashboard panels
        │   └── Shared/_Layout.cshtml       AppBar, Sidebar, navigation, Toast
        └── wwwroot/
            ├── css/site.css                Layout rules
            └── js/
                ├── site.js                 Theme switch, navigation, toast
                └── dashboard.js            Downloads, extraction, merge list
```

## How to run the sample

### Requirements

- .NET 8 SDK or later.
- Internet access. The browser loads the Syncfusion scripts and themes from `cdn.syncfusion.com`, and NuGet restores the packages.

### Steps

1. Open a terminal in the project folder:

   ```
   cd src/VisionErp.DocumentManagement
   ```

2. Add your Syncfusion license key (see below).
3. Start the app:

   ```
   dotnet run
   ```

4. Open http://localhost:5192 in a browser.

### Try each feature

1. On **Purchase Order Details**, click **Generate Word**, **Generate PDF** and **Export Excel**. Each click downloads a file.
2. On **PDF Processing**, choose a PDF (for example the one you just generated) and click **Extract Text**.
3. On **Merge PDFs**, choose two or more files, reorder them if you want, and click **Merge & Download**.
4. Use the **Dark mode** switch in the top bar to change the theme.

### Host under a base path

To serve the app under a path such as `/syncfusion-vision-erp-document-management-aspnetcore`, set the `PathBase` setting. `appsettings.Production.json` already sets it. You can also use an environment variable:

```
set PathBase=/syncfusion-vision-erp-document-management-aspnetcore
```

How it works:

- The app accepts requests with the prefix and without it, so it works whether the load balancer keeps the prefix or removes it.
- Every generated link, script, stylesheet and fetch call includes the prefix. The page stores it in `data-base` on the `body` element, and `dashboard.js` reads it.
- `X-Forwarded-For`, `X-Forwarded-Proto` and `X-Forwarded-Host` are trusted, because the load balancer ends TLS.
- `GET /healthz` returns `OK`. Use it as the load balancer health check path.
- With no `PathBase` (local development), the app runs at the root URL.

### License key

Without a key, Syncfusion adds a trial message to the generated PDFs. `Program.cs` reads the key from user secrets or from an environment variable. Do not put the key in source files.

```
dotnet user-secrets init
dotnet user-secrets set "Syncfusion:LicenseKey" "<your key>"
```

Or, in a Windows command prompt:

```
set SYNCFUSION_LICENSE_KEY=<your key>
```
