using ASUDorms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ASUDorms.Infrastructure.Data.Configurations
{
    public class OutstandingPaymentItemConfiguration : IEntityTypeConfiguration<OutstandingPaymentItem>
    {
        public void Configure(EntityTypeBuilder<OutstandingPaymentItem> builder)
        {
            builder.HasOne(o => o.Student)
                .WithMany(s => s.OutstandingPaymentItems)
                .HasForeignKey(o => o.StudentNationalId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(o => o.DormLocation)
                .WithMany(d => d.OutstandingPaymentItems)
                .HasForeignKey(o => o.DormLocationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Property(o => o.Reason)
                .HasConversion<string>();

            builder.Property(o => o.Amount)
                .HasPrecision(18, 2);

            builder.Property(o => o.PaidAmount)
                .HasPrecision(18, 2);

            builder.HasIndex(o => o.StudentNationalId)
                .HasDatabaseName("IX_OutstandingPaymentItems_Student");

            builder.HasIndex(o => new { o.StudentNationalId, o.Reason, o.IsPaid })
                .HasDatabaseName("IX_OutstandingPaymentItems_Student_Reason_IsPaid");

            builder.HasIndex(o => o.DormLocationId)
                .HasDatabaseName("IX_OutstandingPaymentItems_DormLocation");
        }
    }
}
