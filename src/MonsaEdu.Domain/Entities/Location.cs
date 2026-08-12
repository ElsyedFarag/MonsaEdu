using MonsaEdu.Domain.Common;

namespace MonsaEdu.Domain.Entities;

public class Governorate : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public string Name { get; set; } = null!;
    public ICollection<Center> Centers { get; set; } = new List<Center>();
}

public class Center : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public int GovernorateId { get; set; }
    public Governorate Governorate { get; set; } = null!;
    public string Name { get; set; } = null!;
}

public class Grade : BaseEntity
{
    public string Name { get; set; } = null!;
    public int Level { get; set; }
    public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
}
