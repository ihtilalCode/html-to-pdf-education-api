# HTML to PDF Education Report API

A professional ASP.NET Core Web API project that generates education report PDFs from HTML templates using **PuppeteerSharp** and **Scriban**.

The application provides a user-friendly web interface where users can enter training information and automatically generate a professional PDF report.

---

## Features

- Generate PDF reports from HTML templates
- Dynamic education report generation
- Professional training report layout
- User-friendly web interface
- Automatic PDF download
- Automatic VAT calculation
- Company and participant information
- Instructor and course details
- Training curriculum section
- Signature area
- Custom page header and footer
- Layered architecture (Controller - Service - Model)

---

## Technologies

- ASP.NET Core Web API (.NET 9)
- C#
- PuppeteerSharp
- Scriban Template Engine
- HTML5
- CSS3
- JavaScript
- REST API

---

## Project Structure

```
HtmlToPdfApiEducation
│
├── Controllers
│   └── PdfController.cs
│
├── Models
│   ├── EducationReportRequest.cs
│   └── ContentTopic.cs
│
├── Services
│   └── PdfGeneratorService.cs
│
├── Templates
│   └── educationtemplate.html
│
├── wwwroot
│   └── index.html
│
├── Program.cs
├── appsettings.json
└── README.md
```

---

## Workflow

1. User fills in the education report form.
2. The form data is sent to the ASP.NET Core Web API.
3. Scriban renders the HTML template using the submitted data.
4. PuppeteerSharp converts the rendered HTML into a PDF document.
5. The generated PDF is automatically downloaded by the user.

---

## Report Contents

The generated PDF includes:

- Report Number
- Report Date
- Company Information
- Course Information
- Category
- Duration
- Start & End Date
- Instructor Details
- Training Curriculum
- Pricing Information
- VAT Calculation
- Total Amount
- Buyer Information
- Signature Area

---

## Screenshots

### Education Form

> Add a screenshot of the web form here.

### Generated PDF Report

> Add a screenshot of the generated PDF here.

---

## What I Learned

During this project I gained hands-on experience with:

- ASP.NET Core Web API development
- REST API design
- Layered Architecture
- Dynamic HTML template rendering
- PDF generation using PuppeteerSharp
- Scriban Template Engine
- JavaScript Fetch API
- HTML & CSS report design
- Error handling and debugging
- Git & GitHub workflow

---

## Future Improvements

- Authentication & Authorization
- Database integration
- Multiple report templates
- Company logo upload
- Email delivery
- Docker support

---

## Author

**Hilal Altuntaş**

Computer Programming Graduate

GitHub: https://github.com/ihtilalCode
