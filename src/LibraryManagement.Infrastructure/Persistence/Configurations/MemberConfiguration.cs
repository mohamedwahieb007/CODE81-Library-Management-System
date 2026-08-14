using LibraryManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LibraryManagement.Infrastructure.Persistence.Configurations;

public class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.ToTable("Members");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.FullName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(m => m.Email)
            .HasMaxLength(256)
            .IsRequired();

        builder.HasIndex(m => m.Email)
            .IsUnique();

        builder.Property(m => m.PhoneNumber)
            .HasMaxLength(30);

        builder.Property(m => m.Address)
            .HasMaxLength(500);

        builder.Property(m => m.MembershipDate)
            .IsRequired();

        builder.Property(m => m.IsActive)
            .HasDefaultValue(true);

        builder.Property(m => m.CreatedAt)
            .IsRequired();
    }
}
