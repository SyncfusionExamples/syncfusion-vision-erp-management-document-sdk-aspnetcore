using Microsoft.AspNetCore.HttpOverrides;
using Syncfusion.Licensing;
using VisionErp.DocumentManagement.Services;

var builder = WebApplication.CreateBuilder(args);

// The key is never stored in source: set SYNCFUSION_LICENSE_KEY or user-secrets "Syncfusion:LicenseKey".
var licenseKey = builder.Configuration["Syncfusion:LicenseKey"]
                 ?? Environment.GetEnvironmentVariable("SYNCFUSION_LICENSE_KEY");
if (!string.IsNullOrWhiteSpace(licenseKey))
    SyncfusionLicenseProvider.RegisterLicense(licenseKey);

builder.Services.AddSingleton(new LicenseStatus(!string.IsNullOrWhiteSpace(licenseKey)));
builder.Services.AddControllersWithViews();
builder.Services.AddAntiforgery(o => o.HeaderName = "RequestVerificationToken");
builder.Services.AddSingleton<IPurchaseOrderRepository, PurchaseOrderRepository>();
builder.Services.AddSingleton<IWordDocumentService, WordDocumentService>();
builder.Services.AddSingleton<IExcelReportService, ExcelReportService>();
builder.Services.AddSingleton<IPdfToolsService, PdfToolsService>();
builder.Services.AddSingleton<IDocumentToPdfConverter, DocumentToPdfConverter>();

// Behind a load balancer the app must trust the forwarded scheme and host. The load balancer
// is the only way in, so the default loopback-only proxy check is cleared.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();

// Base path, for example "/syncfusion-vision-erp-document-management-aspnetcore". Set it with the
// PathBase setting or environment variable. Requests work whether or not the load balancer strips
// the prefix, and generated links always include it.
var pathBase = (builder.Configuration["PathBase"] ?? "").TrimEnd('/');
if (pathBase.Length > 0)
{
    if (!pathBase.StartsWith('/')) pathBase = "/" + pathBase;
    var basePath = new PathString(pathBase);
    app.Use((context, next) =>
    {
        if (context.Request.Path.StartsWithSegments(basePath, out var remaining))
            context.Request.Path = remaining;
        context.Request.PathBase = context.Request.PathBase.Add(basePath);
        return next();
    });
}

if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
else
{
    // TLS ends at the load balancer, so the app does not redirect to HTTPS itself.
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.MapGet("/healthz", () => Results.Text("OK"));

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
