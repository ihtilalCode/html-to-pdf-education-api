namespace HtmlToPdfApiEducation.Models;

/// <summary>
/// Dijital eğitim raporu PDF'i için istek modeli.
/// Bir eğitimin (ders) satış/katılım kaydını temsil eder: ders bilgisi,
/// eğitmen, içerik (müfredat), ücret, eğitimi veren şirket ve satın alan bilgisi.
/// </summary>
public class EducationReportRequest
{
    public string ReportNumber { get; set; } = "";
    public DateTime ReportDate { get; set; } = DateTime.Now;

    // ---- Ders / Eğitim bilgisi ----
    public string CourseName { get; set; } = "";
    public string CourseCategory { get; set; } = "";   // örn: "Yazılım", "İSG", "Yönetim"
    public double DurationHours { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string Location { get; set; } = "";         // "Online" / "Yüz yüze - İstanbul" vb.

    // ---- Eğitmen bilgisi ----
    public string InstructorName { get; set; } = "";
    public string InstructorTitle { get; set; } = "";
    public string? InstructorBio { get; set; }

    // ---- Eğitim içeriği / müfredat ----
    public List<ContentTopic> ContentTopics { get; set; } = new();

    // ---- Ücretlendirme ----
    public decimal Price { get; set; }
    public decimal? VatRate { get; set; }              // örn: 20  (%20 KDV)
    public string Currency { get; set; } = "TRY";

    // ---- Eğitimi veren şirket ----
    public string ProviderCompanyName { get; set; } = "";
    public string ProviderAddress { get; set; } = "";
    public string ProviderTaxNumber { get; set; } = "";
    public string ProviderPhone { get; set; } = "";
    public string ProviderEmail { get; set; } = "";
    public string? LogoBase64 { get; set; }             // "data:image/png;base64,...."

    // ---- Satın alan / katılımcı bilgisi ----
    public string BuyerName { get; set; } = "";         // kişi veya yetkili adı
    public string? BuyerCompany { get; set; }            // satın alan şirket (varsa)
    public string? BuyerEmail { get; set; }
    public string? BuyerPhone { get; set; }
}

public class ContentTopic
{
    public string Title { get; set; } = "";
    public string? Description { get; set; }
}