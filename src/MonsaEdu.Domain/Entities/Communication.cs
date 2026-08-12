using MonsaEdu.Domain.Common;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Domain.Entities;

public class Notification : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string? Body { get; set; }
    public NotificationChannel Channel { get; set; }
    public bool IsRead { get; set; }
}

// تفضيلات المستخدم لقنوات الإشعارات الخارجية (سجل واحد لكل مستخدم، بينشأ تلقائيًا أول مرة
// يطلبه فيها). InApp (سجل الإشعارات جوه المنصة نفسها) مش قابل للتعطيل عمدًا - هو المصدر
// الأساسي لتاريخ ما حصل، فمفيش خيار لإيقافه بالكامل. القيم الافتراضية كلها true (Opt-out)
// عشان المستخدمين الحاليين (اللي مالهمش سجل تفضيلات لسه) يفضلوا واصلهم كل شيء زي ما هو متوقع.
public class NotificationPreference : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public bool EmailEnabled { get; set; } = true;
    public bool SmsEnabled { get; set; } = true;
    public bool WhatsAppEnabled { get; set; } = true;
    public bool PushEnabled { get; set; } = true;
}

public class Conversation : BaseEntity
{
    public int User1Id { get; set; }
    public User User1 { get; set; } = null!;
    public int User2Id { get; set; }
    public User User2 { get; set; } = null!;

    public ICollection<Message> Messages { get; set; } = new List<Message>();
}

public class Message : BaseEntity
{
    public int ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;
    public int SenderId { get; set; }
    public User Sender { get; set; } = null!;
    public string? Body { get; set; }
    public string? AttachmentUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}

public class Review : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public int TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;
    public short Rating { get; set; }
    public string? Comment { get; set; }
}
