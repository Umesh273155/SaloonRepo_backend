
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonSphere.Core.Entities;

namespace SalonSphere.Infrastructure.Data.Configurations
{
    public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> builder)
        {
            // Table
            builder.ToTable("Customers");

            // Primary Key
            builder.HasKey(c => c.CustomerId);
            // Properties
            builder.Property(c => c.CustomerName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(c => c.Email)
               .HasMaxLength(150);

            builder.Property(c => c.Phone)
             .IsRequired()
             .HasMaxLength(15);

            builder.Property(c => c.CustomerType)
              .IsRequired()
              .HasMaxLength(20)
              .HasDefaultValue("New");

            builder.Property(c => c.IsActive)
             .IsRequired()
             .HasDefaultValue(true);


            builder.Property(c => c.CreatedAt).IsRequired();

            builder.Property(c => c.UpdatedAt)
                .IsRequired(false);

            // Unique Phone Number Per Salon
            builder.HasIndex(c => new { c.SalonId, c.Phone })
                .IsUnique();

            // Salon Relationship
            builder.HasOne(c => c.Salon)
                .WithMany()
                .HasForeignKey(c => c.SalonId)
                .OnDelete(DeleteBehavior.Restrict);

            // Customer - Appointment Relationship
            builder.HasMany(c => c.Appointments)
                .WithOne(a => a.Customer)
                .HasForeignKey(a => a.CustomerId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Property(x => x.IsMarketingConsent)
            .IsRequired()
            .HasDefaultValue(true);

            builder.Property(x => x.MarketingConsentAt)
           .IsRequired(false);


        }
    }
}
