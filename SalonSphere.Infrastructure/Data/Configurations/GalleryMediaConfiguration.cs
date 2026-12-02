
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonSphere.Core.Entities;

namespace SalonSphere.Infrastructure.Data.Configurations
{
    public class GalleryMediaConfiguration : IEntityTypeConfiguration<GalleryMedia>
    {
        public void Configure(EntityTypeBuilder<GalleryMedia> builder)
        {
            builder.ToTable("GalleryMedia");

            builder.HasKey(x => x.GalleryMediaId);

            builder.Property(x => x.GalleryMediaId)
                .ValueGeneratedOnAdd();

            builder.Property(x => x.Title)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(x => x.Description)
                .HasMaxLength(500);

            builder.Property(x => x.MediaType)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(x => x.Category)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(x => x.MediaUrl)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(x => x.ThumbnailUrl)
                .HasMaxLength(500);

            builder.Property(x => x.IsActive)
                .HasDefaultValue(true);

            builder.Property(x => x.DisplayOrder)
                .HasDefaultValue(0);

            builder.Property(x => x.CreatedAt)
                .IsRequired()
                .ValueGeneratedNever();

            builder.HasOne(x => x.Salon)
                .WithMany(x => x.GalleryMedia)
                .HasForeignKey(x => x.SalonId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => new
            {
                x.SalonId,
                x.IsActive
            });

            builder.HasIndex(x => new
            {
                x.SalonId,
                x.Category
            });
        }
    }
}
