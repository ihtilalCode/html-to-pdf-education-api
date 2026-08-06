using System.Globalization;
using System.IO;
using System.Linq;
using HtmlToPdfApiEducation.Models;
using PuppeteerSharp;
using PuppeteerSharp.Media;
using Scriban;

namespace HtmlToPdfApiEducation.Services;

public class PdfGeneratorService
{
    private readonly string _templatePath;
    private readonly ILogger<PdfGeneratorService> _logger;
    private readonly string? _executablePath;
    private static readonly CultureInfo Tr = CreateCultureInfo("tr-TR");

    private static readonly SemaphoreSlim BrowserFetchLock = new(1, 1);
    private static bool _browserDownloaded;

    public PdfGeneratorService(IWebHostEnvironment env, ILogger<PdfGeneratorService> logger)
    {
        _templatePath = Path.Combine(env.ContentRootPath, "Templates", "educationtemplate.html");
        _logger = logger;

        // If a system-installed Chrome/Chromium is available, set its path via env var to avoid runtime download.
        // e.g. set PUPPETEER_EXECUTABLE_PATH or CHROME_PATH in environment or in launchSettings.
        _executablePath = Environment.GetEnvironmentVariable("PUPPETEER_EXECUTABLE_PATH")
                          ?? Environment.GetEnvironmentVariable("CHROME_PATH");
    }

    private static CultureInfo CreateCultureInfo(string name)
    {
        try
        {
            return new CultureInfo(name);
        }
        catch (CultureNotFoundException)
        {
            // App may be running in globalization-invariant mode (e.g. single-file publish on some platforms).
            // Fall back to invariant culture to avoid TypeInitializationException.
            return CultureInfo.InvariantCulture;
        }
    }

    public async Task<byte[]> GenerateEducationReportPdfAsync(EducationReportRequest request)
    {
        var html = await BuildHtmlAsync(request);
        return await RenderPdfAsync(html, request);
    }

    private async Task<string> BuildHtmlAsync(EducationReportRequest request)
    {
        if (!File.Exists(_templatePath))
        {
            _logger.LogError("Template not found at path: {Path}", _templatePath);
            throw new FileNotFoundException($"Şablon dosyası bulunamadı: {_templatePath}");
        }

        _logger.LogDebug("Reading template from {Path}", _templatePath);
        var templateText = await File.ReadAllTextAsync(_templatePath);
        var template = Template.Parse(templateText);

        if (template.HasErrors)
        {
            throw new InvalidOperationException(
                "Şablon hatalı: " + string.Join("; ", template.Messages));
        }

        // KDV ve toplam hesaplama
        decimal? vatAmount = null;
        decimal totalAmount = request.Price;
        if (request.VatRate is > 0)
        {
            vatAmount = Math.Round(request.Price * (request.VatRate.Value / 100m), 2);
            totalAmount = request.Price + vatAmount.Value;
        }

        // Log some incoming values for easier debugging
        _logger.LogDebug("Building model: ReportNumber={ReportNumber}, ReportDate={ReportDate}, Price={Price}, VatRate={VatRate}",
            request.ReportNumber, request.ReportDate, request.Price, request.VatRate);

        var model = new
            {
                report_number = request.ReportNumber,
            report_date = request.ReportDate.ToString("dd.MM.yyyy", Tr),

                course_name = request.CourseName,
                course_category = request.CourseCategory,
                duration_hours = request.DurationHours.ToString("0.##", Tr),
                start_date = request.StartDate?.ToString("dd.MM.yyyy", Tr),
                end_date = request.EndDate?.ToString("dd.MM.yyyy", Tr),
                location = request.Location,

                instructor_name = request.InstructorName,
                instructor_title = request.InstructorTitle,
                instructor_bio = request.InstructorBio,

                // Materialize the topics to avoid deferred execution issues and guard against null
                content_topics = (request.ContentTopics ?? Enumerable.Empty<ContentTopic>())
                    .Select((t, i) => new
                    {
                        index = i + 1,
                        title = t?.Title ?? string.Empty,
                        description = t?.Description ?? string.Empty
                    })
                    .ToArray(),

                price = request.Price.ToString("N2", Tr),
                vat_rate = request.VatRate?.ToString("0.##", Tr),
                vat_amount = vatAmount?.ToString("N2", Tr),
                total_amount = totalAmount.ToString("N2", Tr),
                currency = request.Currency,

                provider_company_name = request.ProviderCompanyName,
                provider_address = request.ProviderAddress,
                provider_tax_number = request.ProviderTaxNumber,
                provider_phone = request.ProviderPhone,
                provider_email = request.ProviderEmail,
                logo_base64 = request.LogoBase64,

                buyer_name = request.BuyerName,
                buyer_company = request.BuyerCompany,
                buyer_email = request.BuyerEmail,
                buyer_phone = request.BuyerPhone
            };

        return await template.RenderAsync(model);
    }

    private async Task<byte[]> RenderPdfAsync(string html, EducationReportRequest request)
    {
        // If no external executable path provided, ensure Chromium is downloaded first.
        if (string.IsNullOrWhiteSpace(_executablePath) || !File.Exists(_executablePath))
        {
            // Try to ensure browser is downloaded but avoid blocking the request indefinitely.
            var downloadTask = EnsureBrowserDownloadedAsync();
            var completed = await Task.WhenAny(downloadTask, Task.Delay(TimeSpan.FromSeconds(30)));
            if (completed != downloadTask)
            {
                _logger.LogWarning("Chromium is still downloading. Prompting client to retry shortly.");
                throw new InvalidOperationException("Chromium halen indiriliyor. Lütfen birkaç saniye sonra tekrar deneyin.");
            }
            // await downloadTask; // already completed
        }

        var launchOptions = new LaunchOptions
        {
            Headless = true,
            Args = new[] { "--no-sandbox", "--disable-setuid-sandbox" }
        };

        if (!string.IsNullOrWhiteSpace(_executablePath) && File.Exists(_executablePath))
        {
            launchOptions.ExecutablePath = _executablePath;
            _logger.LogInformation("Launching Chromium from provided executable path: {path}", _executablePath);
        }

        await using var browser = await Puppeteer.LaunchAsync(launchOptions);

        await using var page = await browser.NewPageAsync();

        // set content with timeout guard - some external resources may hang networkidle
        var setContentTask = page.SetContentAsync(html, new NavigationOptions
        {
            // Use Load instead of Networkidle0 to avoid hanging when external resources cannot be fetched
            WaitUntil = new[] { WaitUntilNavigation.Load }
        });

        var setContentCompleted = await Task.WhenAny(setContentTask, Task.Delay(TimeSpan.FromSeconds(30)));
        if (setContentCompleted != setContentTask)
        {
            _logger.LogError("Sayfa içeriği yüklenirken zaman aşımı oluştu.");
            throw new TimeoutException("Sayfa içeriği yüklenirken zaman aşımı oluştu.");
        }
        await setContentTask; // propagate exceptions

        var headerTemplate = $"""
            <div style="font-size:9px; width:100%; padding:0 20px; display:flex;
                        align-items:center; justify-content:space-between; color:#555;
                        font-family:Arial, sans-serif;">
                <span>{System.Net.WebUtility.HtmlEncode(request.ProviderCompanyName)}</span>
                <span>Eğitim Raporu &ndash; {System.Net.WebUtility.HtmlEncode(request.ReportNumber)}</span>
            </div>
            """;

        const string footerTemplate = """
            <div style="font-size:9px; width:100%; padding:0 20px; display:flex;
                        justify-content:flex-end; color:#555; font-family:Arial, sans-serif;">
                <span>Sayfa <span class="pageNumber"></span> / <span class="totalPages"></span></span>
            </div>
            """;

        // generate pdf with timeout guard
        var pdfTask = page.PdfDataAsync(new PdfOptions
        {
            Format = PaperFormat.A4,
            PrintBackground = true,
            DisplayHeaderFooter = true,
            HeaderTemplate = headerTemplate,
            FooterTemplate = footerTemplate,
            MarginOptions = new MarginOptions
            {
                Top = "70px",
                Bottom = "50px",
                Left = "35px",
                Right = "35px"
            }
        });

        var pdfCompleted = await Task.WhenAny(pdfTask, Task.Delay(TimeSpan.FromSeconds(30)));
        if (pdfCompleted != pdfTask)
        {
            _logger.LogError("PDF oluşturulurken zaman aşımı oluştu.");
            throw new TimeoutException("PDF oluşturulurken zaman aşımı oluştu.");
        }

        var pdfBytes = await pdfTask;
        return pdfBytes;
    }

    private async Task EnsureBrowserDownloadedAsync()
    {
        if (_browserDownloaded) return;

        await BrowserFetchLock.WaitAsync();
        try
        {
            if (_browserDownloaded) return;

            _logger.LogInformation("Chromium indiriliyor (ilk çalıştırma)...");
            var browserFetcher = new BrowserFetcher();
            await browserFetcher.DownloadAsync();
            _browserDownloaded = true;
        }
        finally
        {
            BrowserFetchLock.Release();
        }
    }

    // Public helper to trigger Chromium download during app startup if desired.
    public Task PreloadChromiumAsync()
        => EnsureBrowserDownloadedAsync();
}
