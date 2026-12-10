

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonSphere.Core.Entities;

namespace SalonSphere.Infrastructure.Data.Configurations
{
    public class OfferEmailLogConfiguration : IEntityTypeConfiguration<OfferEmailLog>
    {
        public void Configure(EntityTypeBuilder<OfferEmailLog> builder)
        {
            builder.ToTable("OfferEmailLogs");

            builder.HasKey(x => x.OfferEmailLogId);

            builder.Property(x => x.Email)
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(x => x.Status)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue("Pending");

            builder.Property(x => x.ErrorMessage)
                .HasMaxLength(2000);

            builder.Property(x => x.CreatedAt)
                .IsRequired();

            // Prevent duplicate email logs for the same offer and customer
            builder.HasIndex(x => new { x.OfferId, x.CustomerId })
                .IsUnique();

            builder.HasIndex(x => x.SalonId);

            // Salon relationship
            builder.HasOne(x => x.Salon)
                .WithMany()
                .HasForeignKey(x => x.SalonId)
                .OnDelete(DeleteBehavior.Restrict);

            // Offer relationship
            builder.HasOne(x => x.Offer)
                .WithMany()
                .HasForeignKey(x => x.OfferId)
                .OnDelete(DeleteBehavior.Restrict);

            // Customer relationship
            builder.HasOne(x => x.Customer)
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        }

    }
}