using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonSphere.Core.Entities;

namespace SalonSphere.Infrastructure.Data.Configurations
{
    public class CouponUsageConfiguration : IEntityTypeConfiguration<CouponUsage>
    {
        public void Configure(EntityTypeBuilder<CouponUsage> builder)
        {
            builder.HasKey(x => x.CouponUsageId);

            builder.Property(x => x.CouponCode)
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(x => x.CustomerEmail)
                .HasMaxLength(254);

            builder.Property(x => x.CustomerPhone)
                .HasMaxLength(20);

            builder.Property(x => x.OriginalAmount)
                .HasPrecision(10, 2);

            builder.Property(x => x.DiscountAmount)
                .HasPrecision(10, 2);

            builder.Property(x => x.FinalAmount)
                .HasPrecision(10, 2);

            builder.Property(x => x.UsedAt)
                .IsRequired();

            // One coupon usage record per appointment
            builder.HasIndex(x => x.AppointmentId).IsUnique();

            // Coupon relationship
            builder.HasOne(x => x.Coupon)
                .WithMany(x => x.CouponUsages)
                .HasForeignKey(x => x.CouponId)
                .OnDelete(DeleteBehavior.Restrict);

            // Appointment relationship
            builder.HasOne(x => x.Appointment)
                .WithMany()
                .HasForeignKey(x => x.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}