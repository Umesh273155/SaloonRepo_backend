
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonSphere.Core.Entities;

namespace SalonSphere.Infrastructure.Data.Configurations
{
    public class CouponConfiguration : IEntityTypeConfiguration<Coupon>
    {
        public void Configure(EntityTypeBuilder<Coupon> builder)
        {
            builder.HasKey(x => x.CouponId);

            builder.Property(x => x.Code)
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(x => x.Description)
                .HasMaxLength(300);

            builder.Property(x => x.DiscountType)
                .HasMaxLength(20)
                .IsRequired();

            builder.Property(x => x.DiscountValue)
                .HasPrecision(10, 2)
                .IsRequired();

            builder.Property(x => x.MinimumBookingAmount)
                .HasPrecision(10, 2);

            builder.Property(x => x.MaximumDiscount)
                .HasPrecision(10, 2);

            builder.Property(x => x.Eligibility)
                .HasMaxLength(30)
                .IsRequired();

            builder.Property(x => x.IsActive)
                .HasDefaultValue(true);

            builder.Property(x => x.CreatedAt)
                .IsRequired();

            // Coupon code unique per salon
            builder.HasIndex(x => new { x.SalonId, x.Code })
                .IsUnique();

            // Salon relationship
            builder.HasOne(x => x.Salon)
                .WithMany()
                .HasForeignKey(x => x.SalonId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}