using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Infrastructure.Persistence.Configurations;

public class PaymentMethodSettingConfiguration : IEntityTypeConfiguration<PaymentMethodSetting>
{
    public void Configure(EntityTypeBuilder<PaymentMethodSetting> builder)
    {
        builder.HasIndex(p => p.Method).IsUnique();
        builder.Property(p => p.DisplayNameAr).HasMaxLength(100);
        builder.Property(p => p.Instructions).HasMaxLength(500);
    }
}

public class AdvertisementConfiguration : IEntityTypeConfiguration<Advertisement>
{
    public void Configure(EntityTypeBuilder<Advertisement> builder)
    {
        builder.Property(a => a.Title).HasMaxLength(150);
        builder.Property(a => a.ImageUrl).HasMaxLength(500);
        builder.Property(a => a.LinkUrl).HasMaxLength(500);
    }
}
