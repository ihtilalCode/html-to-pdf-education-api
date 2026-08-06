using HtmlToPdfApiEducation.Models;
using HtmlToPdfApiEducation.Services;
using System.IO;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<PdfGeneratorService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
// Allow cross-origin requests from browser clients during development/testing.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();  // wwwroot/index.html'i kök adreste ("/") otomatik sunar
app.UseStaticFiles();   // wwwroot altýndaki dosyalarý (html, css, js) yayýnlar

app.UseCors("AllowAll");

// Start Chromium download in background to avoid long delay on first request.
try
{
    var pdfSvc = app.Services.GetRequiredService<PdfGeneratorService>();
    _ = Task.Run(() => pdfSvc.PreloadChromiumAsync());
}
catch
{
    // ignore - service may not be available in some environments
}

app.MapPost("/api/pdf/egitim-raporu", async (EducationReportRequest request, PdfGeneratorService pdfService, ILogger<Program> logger) =>
{
    logger.LogInformation("PDF generation request received: CourseName={CourseName}, Price={Price}", request?.CourseName, request?.Price);

    if (request is null)
    {
        logger.LogWarning("Empty request body for PDF generation.");
        return Results.BadRequest("Request gövdesi boþ.");
    }

    if (string.IsNullOrWhiteSpace(request.CourseName))
    {
        logger.LogWarning("CourseName missing in request.");
        return Results.BadRequest("CourseName (Eðitim Adý) alaný zorunludur.");
    }

    try
    {
        var pdfBytes = await pdfService.GenerateEducationReportPdfAsync(request);
        var safeCourseName = string.Join("_", request.CourseName.Split(Path.GetInvalidFileNameChars()));
        var fileName = $"Egitim_Raporu_{safeCourseName}.pdf";

        logger.LogInformation("PDF generated successfully for CourseName={CourseName}", request.CourseName);
        return Results.File(pdfBytes, "application/pdf", fileName);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error while generating PDF for CourseName={CourseName}", request.CourseName);
        // Return error message to client for easier debugging in dev environment
        return Results.Problem(detail: ex.Message, statusCode: 500);
    }
})
.WithName("EgitimRaporuOlustur");

app.Run();
