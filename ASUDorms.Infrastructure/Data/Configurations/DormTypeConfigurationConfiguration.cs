using ASUDorms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ASUDorms.Infrastructure.Data.Configurations
{
    public class DormTypeConfigurationConfiguration : IEntityTypeConfiguration<DormTypeConfiguration>
    {
        public void Configure(EntityTypeBuilder<DormTypeConfiguration> builder)
        {
            builder.HasKey(d => d.Id);

            builder.HasOne(d => d.DormLocation)
                .WithMany(dl => dl.DormTypeConfigurations)
                .HasForeignKey(d => d.DormLocationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Property(d => d.DormTypeName)
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(d => d.MonthlyFeeAmount)
                .HasPrecision(18, 2);

            // Unique constraint: one dorm type per location
            builder.HasIndex(d => new { d.DormLocationId, d.DormTypeName })
                .IsUnique()
                .HasDatabaseName("IX_DormTypeConfigurations_Location_Type");
        }
    }
}
