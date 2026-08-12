using System.Text;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Features.Sitemap.Queries.GetSitemapData;

namespace MonsaEdu.Api.Controllers;

// Endpoint عام (بدون بادئة /api) بيبني sitemap.xml ديناميكيًا وقت الطلب، شامل الصفحات الثابتة
// + كل مادة منشورة وكل مدرس معتمد فعليًا - عكس ملف sitemap.xml الثابت في الفرونت اند (public/)
// اللي بيغطي بس الصفحات الثابتة (الرئيسية، الشروط، سياسة الخصوصية..) لأنه بيتبني وقت الـ build.
//
// للنشر: اعمل الفرونت اند بروكسي لمسار /sitemap.xml (ونفس الكلام لـ /robots.txt لو حبيت تتحكم
// فيه من الباك اند كمان) على الباك اند بدل ما يقدّمه كملف ثابت - مثال Nginx:
//   location = /sitemap.xml { proxy_pass http://backend-upstream/sitemap.xml; }
// من غير الإعداد ده، الفرونت اند هيقدّم نسخته الثابتة هو (public/sitemap.xml) وده تمام برضو
// كبداية، بس مش هيعكس مواد جديدة اتضافت من غير عمل build جديد للفرونت اند.
[ApiController]
[Route("sitemap.xml")]
[AllowAnonymous]
public class SitemapController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly IConfiguration _config;

    public SitemapController(ISender mediator, IConfiguration config)
    {
        _mediator = mediator;
        _config = config;
    }

    [HttpGet]
    public async Task<ContentResult> Get()
    {
        var data = await _mediator.Send(new GetSitemapDataQuery());

        // عنوان الفرونت اند (مش الباك اند) - الروابط جوه الـ sitemap لازم تشاور على صفحات
        // React الفعلية اللي المستخدم/الزاحف هيتفاعل معاها، مش على الـ API نفسه.
        // نفس متغير VITE_SITE_URL المستخدم في الفرونت اند (راجع Seo.tsx) - حطه في appsettings
        // (Sitemap:FrontendBaseUrl) وقت النشر بدل القيمة الافتراضية دي.
        var baseUrl = (_config["Sitemap:FrontendBaseUrl"] ?? "https://example.com").TrimEnd('/');

        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        sb.Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");

        void AddUrl(string path, DateTime? lastModified = null, string changeFreq = "weekly", string priority = "0.5")
        {
            sb.Append("  <url>\n");
            sb.Append($"    <loc>{System.Security.SecurityElement.Escape(baseUrl + path)}</loc>\n");
            if (lastModified.HasValue)
                sb.Append($"    <lastmod>{lastModified.Value:yyyy-MM-dd}</lastmod>\n");
            sb.Append($"    <changefreq>{changeFreq}</changefreq>\n");
            sb.Append($"    <priority>{priority}</priority>\n");
            sb.Append("  </url>\n");
        }

        // صفحات ثابتة عامة (بدون تسجيل دخول ومفيدة فعليًا لمحرك البحث)
        AddUrl("/", changeFreq: "daily", priority: "1.0");
        AddUrl("/register", priority: "0.6");
        AddUrl("/privacy-policy", changeFreq: "yearly", priority: "0.2");
        AddUrl("/terms", changeFreq: "yearly", priority: "0.2");

        foreach (var course in data.Courses)
            AddUrl($"/courses/{course.Id}", course.LastModified, priority: "0.9");

        foreach (var teacher in data.Teachers)
            AddUrl($"/teachers/{teacher.Id}", teacher.LastModified, priority: "0.7");

        sb.Append("</urlset>\n");

        return Content(sb.ToString(), "application/xml", Encoding.UTF8);
    }
}
