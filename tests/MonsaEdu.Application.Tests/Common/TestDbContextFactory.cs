using Microsoft.EntityFrameworkCore;
using MonsaEdu.Infrastructure.Persistence;

namespace MonsaEdu.Application.Tests.Common;

// بيبني ApplicationDbContext حقيقي (نفس الكلاس المستخدم في الإنتاج) لكن فوق EF Core InMemory
// بدل SQL Server. كده بنختبر الـ Handlers ضد نفس الـ OnModelCreating/Query Filters/Soft Delete
// الحقيقية، مش ضد Mock مصطنع للـ DbSet ممكن يفوّت سلوك حقيقي (زي فلتر الحذف الناعم).
// كل اختبار بياخد قاعدة بيانات منفصلة تمامًا (اسم عشوائي) عشان محدش يأثر على التاني.
public static class TestDbContextFactory
{
    public static ApplicationDbContext Create()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;

        return new ApplicationDbContext(options);
    }
}
