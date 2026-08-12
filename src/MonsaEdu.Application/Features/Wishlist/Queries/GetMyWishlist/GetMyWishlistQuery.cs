using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Courses.Queries.GetCourses;

namespace MonsaEdu.Application.Features.Wishlist.Queries.GetMyWishlist;

// قائمة مفضلة الطالب كاملة - نفس شكل CourseListItemDto اللي بترجعه قائمة المواد العادية،
// عشان الفرونت اند يقدر يستخدم نفس مكوّن عرض كارت المادة (CourseCard) من غير تعديل
public record GetMyWishlistQuery(int StudentId) : IRequest<List<CourseListItemDto>>;

public class GetMyWishlistQueryHandler : IRequestHandler<GetMyWishlistQuery, List<CourseListItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetMyWishlistQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CourseListItemDto>> Handle(GetMyWishlistQuery request, CancellationToken cancellationToken)
    {
        return await _db.WishlistItems
            .Where(w => w.StudentId == request.StudentId)
            .OrderByDescending(w => w.CreatedAt)
            .Select(w => w.Course)
            .Select(c => new CourseListItemDto(
                c.Id, c.Title, c.Price, c.CoverImageUrl,
                c.Teacher.User.FullName, c.Subject.Name, c.Grade.Name, c.IsPublished,
                c.Reviews.Count == 0 ? 0 : Math.Round(c.Reviews.Average(r => (double)r.Rating), 1),
                c.Reviews.Count))
            .ToListAsync(cancellationToken);
    }
}

// معرّفات المواد المفضلة بس (من غير تفاصيلها) - خفيفة، بتتجاب مرة واحدة وتُستخدم في أي مكان
// بيظهر فيه كارت مادة عشان نعرف نلوّن أيقونة "❤" المفضلة صح من غير ما نجيب كل التفاصيل
public record GetMyWishlistIdsQuery(int StudentId) : IRequest<List<int>>;

public class GetMyWishlistIdsQueryHandler : IRequestHandler<GetMyWishlistIdsQuery, List<int>>
{
    private readonly IApplicationDbContext _db;

    public GetMyWishlistIdsQueryHandler(IApplicationDbContext db) => _db = db;

    public Task<List<int>> Handle(GetMyWishlistIdsQuery request, CancellationToken cancellationToken) =>
        _db.WishlistItems.Where(w => w.StudentId == request.StudentId).Select(w => w.CourseId).ToListAsync(cancellationToken);
}
