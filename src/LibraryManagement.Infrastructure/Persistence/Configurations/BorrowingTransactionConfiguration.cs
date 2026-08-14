using LibraryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagement.Infrastructure.Persistence.Configurations;

public class BorrowingTransactionConfiguration : IEntityTypeConfiguration<BorrowingTransaction>
{
    public void Configure(EntityTypeBuilder<BorrowingTransaction> builder)
    {
        builder.ToTable("BorrowingTransactions");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.ProcessedByUserId)
            .IsRequired();

        builder.Property(t => t.BorrowDate)
            .IsRequired();

        builder.Property(t => t.DueDate)
            .IsRequired();

        builder.Property(t => t.Status)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(t => t.Notes)
            .HasMaxLength(1000);

        builder.Property(t => t.CreatedAt)
            .IsRequired();

        builder.HasIndex(t => new { t.BookId, t.Status });
        builder.HasIndex(t => new { t.MemberId, t.Status });

        builder.HasOne(t => t.Book)
            .WithMany(b => b.BorrowingTransactions)
            .HasForeignKey(t => t.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Member)
            .WithMany(m => m.BorrowingTransactions)
            .HasForeignKey(t => t.MemberId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.ProcessedBy)
            .WithMany()
            .HasForeignKey(t => t.ProcessedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
