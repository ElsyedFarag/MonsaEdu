using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Infrastructure.Identity;

namespace MonsaEdu.Infrastructure.Persistence;

// بيانات أساسية لازمة عشان النظام يشتغل من أول تشغيل: الأدوار، الصلاحيات،
// المحافظات المصرية، المراحل الدراسية، وباقات الاشتراك، بالإضافة لحساب مدير عام افتراضي
public static class DataSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db, IHostEnvironment env, IConfiguration configuration)
    {
        await SeedRolesAndPermissionsAsync(db);
        await SeedGovernoratesAsync(db);
        await SeedGradesAsync(db);
        await SeedSubjectsAsync(db);
        await SeedSubscriptionPlansAsync(db);
        await SeedBadgesAsync(db);
        await SeedSuperAdminAsync(db, env, configuration);
    }

    private static async Task SeedRolesAndPermissionsAsync(ApplicationDbContext db)
    {
        if (await db.Roles.AnyAsync()) return;

        var roles = new[] { "SuperAdmin", "Admin", "Teacher", "Student", "Parent" }
            .Select(name => new Role { Name = name }).ToList();
        db.Roles.AddRange(roles);

        var permissionCodes = PermissionCodes.All;
        var permissions = permissionCodes.Select(code => new Permission { Code = code }).ToList();
        db.Permissions.AddRange(permissions);

        await db.SaveChangesAsync();

        var superAdmin = roles.First(r => r.Name == "SuperAdmin");
        var admin = roles.First(r => r.Name == "Admin");
        var teacher = roles.First(r => r.Name == "Teacher");

        void Grant(Role role, params string[] codes)
        {
            foreach (var code in codes)
            {
                var permission = permissions.First(p => p.Code == code);
                db.Set<RolePermission>().Add(new RolePermission { RoleId = role.Id, PermissionId = permission.Id });
            }
        }

        Grant(superAdmin, permissionCodes.ToArray()); // المدير العام له كل الصلاحيات
        Grant(admin,
            PermissionCodes.UsersManage, PermissionCodes.CoursesPublish,
            PermissionCodes.PaymentsManage, PermissionCodes.CouponsManage,
            PermissionCodes.WithdrawalsApprove, PermissionCodes.ReportsView);
        // ملحوظة: Admin (بعكس SuperAdmin) عمدًا مالوش governorates.manage - إدارة المحافظات/المراكز
        // مقصورة على SuperAdmin بس (راجع Program.cs وAdminController)
        Grant(teacher,
            PermissionCodes.CoursesCreate, PermissionCodes.CoursesManageOwn,
            PermissionCodes.LessonsManageOwn, PermissionCodes.LiveSessionsManageOwn,
            PermissionCodes.ExamsManageOwn, PermissionCodes.AssignmentsManageOwn);

        await db.SaveChangesAsync();
    }

    private static async Task SeedGovernoratesAsync(ApplicationDbContext db)
    {
        if (await db.Governorates.AnyAsync()) return;

        string[] governorateNames =
        {
            "القاهرة", "الجيزة", "القليوبية", "الإسكندرية", "البحيرة", "مطروح",
            "الدقهلية", "دمياط", "الشرقية", "كفر الشيخ", "الغربية", "المنوفية",
            "بورسعيد", "الإسماعيلية", "السويس", "شمال سيناء", "جنوب سيناء",
            "الفيوم", "بني سويف", "المنيا", "أسيوط", "سوهاج", "قنا", "الأقصر",
            "أسوان", "البحر الأحمر", "الوادي الجديد"
        };

        db.Governorates.AddRange(governorateNames.Select(name => new Governorate { Name = name }));
        await db.SaveChangesAsync();
    }

    // بنضيف أي صفوف/مراحل ناقصة بدل ما نوقف تمامًا لو فيه صفوف موجودة بالفعل - عشان لو ضفنا
    // مرحلة جديدة (زي الجامعية هنا) بعد ما النظام شغال بالفعل على قاعدة بيانات فيها بيانات،
    // الصفوف الجديدة تتضاف من غير ما نكرر أو نلمس الصفوف الموجودة أصلًا
    private static async Task SeedGradesAsync(ApplicationDbContext db)
    {
        var existingLevels = (await db.Grades.Select(g => g.Level).ToListAsync()).ToHashSet();

        var wanted = new List<Grade>();
        for (int i = 1; i <= 6; i++)
            wanted.Add(new Grade { Name = $"الصف {ArabicOrdinal(i)} الابتدائي", Level = i });
        for (int i = 1; i <= 3; i++)
            wanted.Add(new Grade { Name = $"الصف {ArabicOrdinal(i)} الإعدادي", Level = 6 + i });
        for (int i = 1; i <= 3; i++)
            wanted.Add(new Grade { Name = $"الصف {ArabicOrdinal(i)} الثانوي", Level = 9 + i });
        // المرحلة الجامعية: 4 فرق دراسية (Level من 13 لـ 16) - المواد هنا مش بتتزرع تلقائيًا
        // (راجع SeedSubjectsAsync) لأنها بتختلف جدًا حسب الكلية/التخصص، فبتتضاف يدويًا من
        // لوحة الإدارة (Admin > الإعدادات > المواد الدراسية) بعد اختيار الفرقة المطلوبة
        for (int i = 1; i <= 4; i++)
            wanted.Add(new Grade { Name = $"الفرقة {ArabicOrdinal(i)} الجامعية", Level = 12 + i });

        var missing = wanted.Where(g => !existingLevels.Contains(g.Level)).ToList();
        if (missing.Count == 0) return;

        db.Grades.AddRange(missing);
        await db.SaveChangesAsync();
    }

    // مواد دراسية افتراضية لكل صف، عشان المدرسين يقدروا ينشئوا موادهم من أول تشغيل للنظام
    // بدون ما الإدارة تضطر تضيفها يدويًا واحدة واحدة (تقدر تعدّل/تضيف عليها بعد كده من لوحة الإدارة)
    private static async Task SeedSubjectsAsync(ApplicationDbContext db)
    {
        if (await db.Subjects.AnyAsync()) return;

        var grades = await db.Grades.ToListAsync();

        string[] primarySubjects = { "اللغة العربية", "الرياضيات", "اللغة الإنجليزية", "العلوم", "الدراسات الاجتماعية", "التربية الدينية" };
        string[] preparatorySubjects = { "اللغة العربية", "الرياضيات", "اللغة الإنجليزية", "العلوم", "الدراسات الاجتماعية", "التربية الدينية", "الحاسب الآلي" };
        string[] secondarySubjects = { "اللغة العربية", "اللغة الإنجليزية", "الرياضيات", "الفيزياء", "الكيمياء", "الأحياء", "التاريخ", "الجغرافيا", "الفلسفة والمنطق" };

        var subjects = new List<Subject>();
        foreach (var grade in grades)
        {
            var names = grade.Level switch
            {
                <= 6 => primarySubjects,
                <= 9 => preparatorySubjects,
                <= 12 => secondarySubjects,
                // المرحلة الجامعية (Level > 12): مفيش مواد افتراضية موحّدة تصلح لكل الكليات،
                // فبنسيبها فاضية والإدارة/المدرس يضيفوا المواد المناسبة يدويًا
                _ => Array.Empty<string>()
            };

            subjects.AddRange(names.Select(name => new Subject { Name = name, GradeId = grade.Id }));
        }

        db.Subjects.AddRange(subjects);
        await db.SaveChangesAsync();
    }

    private static string ArabicOrdinal(int n) => n switch
    {
        1 => "الأول",
        2 => "الثاني",
        3 => "الثالث",
        4 => "الرابع",
        5 => "الخامس",
        6 => "السادس",
        _ => n.ToString()
    };

    private static async Task SeedSubscriptionPlansAsync(ApplicationDbContext db)
    {
        if (await db.SubscriptionPlans.AnyAsync()) return;

        db.SubscriptionPlans.AddRange(
            new SubscriptionPlan { Name = "شهري", DurationMonths = 1 },
            new SubscriptionPlan { Name = "3 أشهر", DurationMonths = 3 },
            new SubscriptionPlan { Name = "6 أشهر", DurationMonths = 6 },
            new SubscriptionPlan { Name = "سنوي", DurationMonths = 12 }
        );
        await db.SaveChangesAsync();
    }

    // شارات نظام التحفيز الافتراضية - راجع GamificationService لمنطق منح النقاط وتقييم الاستحقاق.
    // مقسّمة لنوعين: شارات "إنجاز" مرتبطة بحدث محدد (أول درس، أول شهادة..)، وشارات "مستوى نقاط"
    // متدرجة (برونزي/فضي/ذهبي/بلاتيني) بتعكس النشاط العام للطالب على المنصة كلها
    private static async Task SeedBadgesAsync(ApplicationDbContext db)
    {
        if (await db.Badges.AnyAsync()) return;

        db.Badges.AddRange(
            new Badge
            {
                Code = "first_lesson", NameAr = "أول خطوة", IconEmoji = "🎯", DisplayOrder = 1,
                DescriptionAr = "أكملت أول درس ليك على المنصة",
                CriteriaType = BadgeCriteriaType.LessonsCompletedCount, Threshold = 1
            },
            new Badge
            {
                Code = "diligent_student", NameAr = "طالب مجتهد", IconEmoji = "📚", DisplayOrder = 2,
                DescriptionAr = "أكملت 20 درسًا",
                CriteriaType = BadgeCriteriaType.LessonsCompletedCount, Threshold = 20
            },
            new Badge
            {
                Code = "attendance_star", NameAr = "نجم الحضور", IconEmoji = "⭐", DisplayOrder = 3,
                DescriptionAr = "حضرت 10 بثوث مباشرة في معادها",
                CriteriaType = BadgeCriteriaType.AttendancePresentCount, Threshold = 10
            },
            new Badge
            {
                Code = "exam_champion", NameAr = "بطل الامتحانات", IconEmoji = "🏆", DisplayOrder = 4,
                DescriptionAr = "نجحت في 5 امتحانات",
                CriteriaType = BadgeCriteriaType.ExamsPassedCount, Threshold = 5
            },
            new Badge
            {
                Code = "perfect_score", NameAr = "علامة كاملة", IconEmoji = "💯", DisplayOrder = 5,
                DescriptionAr = "حصلت على الدرجة النهائية كاملة في امتحان",
                CriteriaType = BadgeCriteriaType.PerfectExamScoreCount, Threshold = 1
            },
            new Badge
            {
                Code = "task_finisher", NameAr = "منجز المهام", IconEmoji = "✅", DisplayOrder = 6,
                DescriptionAr = "سلّمت 10 واجبات في الميعاد",
                CriteriaType = BadgeCriteriaType.AssignmentsOnTimeCount, Threshold = 10
            },
            new Badge
            {
                Code = "proud_graduate", NameAr = "خريج فخور", IconEmoji = "🎓", DisplayOrder = 7,
                DescriptionAr = "حصلت على أول شهادة إتمام مادة",
                CriteriaType = BadgeCriteriaType.CoursesCompletedCount, Threshold = 1
            },
            new Badge
            {
                Code = "points_bronze", NameAr = "بطل برونزي", IconEmoji = "🥉", DisplayOrder = 8,
                DescriptionAr = "جمعت 100 نقطة تحفيز",
                CriteriaType = BadgeCriteriaType.PointsThreshold, Threshold = 100
            },
            new Badge
            {
                Code = "points_silver", NameAr = "بطل فضي", IconEmoji = "🥈", DisplayOrder = 9,
                DescriptionAr = "جمعت 500 نقطة تحفيز",
                CriteriaType = BadgeCriteriaType.PointsThreshold, Threshold = 500
            },
            new Badge
            {
                Code = "points_gold", NameAr = "بطل ذهبي", IconEmoji = "🥇", DisplayOrder = 10,
                DescriptionAr = "جمعت 1500 نقطة تحفيز",
                CriteriaType = BadgeCriteriaType.PointsThreshold, Threshold = 1500
            },
            new Badge
            {
                Code = "points_platinum", NameAr = "بطل بلاتيني", IconEmoji = "💎", DisplayOrder = 11,
                DescriptionAr = "جمعت 5000 نقطة تحفيز",
                CriteriaType = BadgeCriteriaType.PointsThreshold, Threshold = 5000
            }
        );
        await db.SaveChangesAsync();
    }

    private const string DefaultDevAdminEmail = "admin@monsaedu.com";
    private const string DefaultDevAdminPassword = "ChangeMe@12345";

    private static async Task SeedSuperAdminAsync(ApplicationDbContext db, IHostEnvironment env, IConfiguration configuration)
    {
        // في بيئة الإنتاج، لازم بيانات مدير عام حقيقية تتحدد صراحةً عبر متغيرات البيئة
        // (SuperAdmin__Email / SuperAdmin__Password) - مينفعش نسيب الإيميل والباسورد الافتراضيين
        // المعروفين (admin@monsaedu.com / ChangeMe@12345) يتزرعوا زي ما هما في نظام حقيقي.
        // نفس منطق فحص Jwt:Secret الموجود في Program.cs بالظبط.
        var email = configuration["SuperAdmin:Email"];
        var password = configuration["SuperAdmin:Password"];

        if (env.IsProduction())
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || password == DefaultDevAdminPassword)
            {
                throw new InvalidOperationException(
                    "لازم تحدد SuperAdmin:Email و SuperAdmin:Password (بباسورد قوي حقيقي، مش القيمة الافتراضية) " +
                    "عبر متغيرات البيئة قبل التشغيل في بيئة Production.");
            }
        }
        else
        {
            email ??= DefaultDevAdminEmail;
            password ??= DefaultDevAdminPassword;
        }

        if (await db.Users.AnyAsync(u => u.Email == email)) return;

        var superAdminRole = await db.Roles.FirstAsync(r => r.Name == "SuperAdmin");
        var hasher = new PasswordHasher();

        var admin = new User
        {
            FullName = "مدير النظام",
            Email = email,
            PasswordHash = hasher.Hash(password), // ⚠️ (بيئة التطوير فقط) لازم تتغير فورًا بعد أول تشغيل حقيقي
            IsEmailVerified = true,
            IsActive = true
        };
        admin.UserRoles.Add(new UserRole { Role = superAdminRole });

        db.Users.Add(admin);
        await db.SaveChangesAsync();
    }
}
