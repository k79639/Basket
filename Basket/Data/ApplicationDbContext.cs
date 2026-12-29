using Basket.Models;
using Basket.Services;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Basket.Data;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    ICurrentGroup currentGroup)
    : IdentityDbContext<ApplicationUser>(options), IDataProtectionKeyContext
{
    public int? CurrentGroupId => currentGroup.GroupId;
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<BillMember> BillMembers => Set<BillMember>();
    public DbSet<BillItem> BillItems => Set<BillItem>();
    public DbSet<ItemShare> ItemShares => Set<ItemShare>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<GroceryList> GroceryLists => Set<GroceryList>();
    public DbSet<GroceryItem> GroceryItems => Set<GroceryItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Group>(entity =>
        {
            entity.Property(g => g.Name).IsRequired().HasMaxLength(100);
            entity.HasIndex(g => g.Name).IsUnique();
            entity.Property(g => g.HstPercent).HasDefaultValue(13m);
        });

        builder.Entity<Bill>(entity =>
        {
            entity.Property(b => b.PayerUserId).IsRequired();
            entity.Property(b => b.StoreName).HasMaxLength(100);
            entity.Property(b => b.Status).HasDefaultValue(BillStatus.Draft);
            entity.Property(b => b.HstPercent).HasColumnType("numeric");
            entity.HasIndex(b => new { b.GroupId, b.PurchasedOn });
            entity.HasOne(b => b.Group)
                .WithMany()
                .HasForeignKey(b => b.GroupId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(b => b.PayerUser)
                .WithMany()
                .HasForeignKey(b => b.PayerUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<BillMember>(entity =>
        {
            entity.HasKey(bm => new { bm.BillId, bm.UserId });
            entity.HasOne(bm => bm.Bill)
                .WithMany(b => b.Members)
                .HasForeignKey(bm => bm.BillId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(bm => bm.User)
                .WithMany()
                .HasForeignKey(bm => bm.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<BillItem>(entity =>
        {
            entity.Property(i => i.Name).IsRequired().HasMaxLength(200);
            entity.Property(i => i.RawName).HasMaxLength(200);
            entity.Property(i => i.Quantity).HasDefaultValue(1);
            entity.Property(i => i.UnitsPerPack).HasDefaultValue(1);
            entity.HasIndex(i => new { i.BillId, i.Position });
            entity.HasOne(i => i.Bill)
                .WithMany(b => b.Items)
                .HasForeignKey(i => i.BillId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ItemShare>(entity =>
        {
            entity.HasKey(s => new { s.BillItemId, s.UserId });
            entity.HasOne(s => s.BillItem)
                .WithMany(i => i.Shares)
                .HasForeignKey(s => s.BillItemId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Payment>(entity =>
        {
            entity.ToTable(t => t.HasCheckConstraint("CK_Payments_Cents_Positive", "\"Cents\" > 0"));
            entity.Property(p => p.IdempotencyKey).IsRequired().HasMaxLength(64);
            entity.HasIndex(p => new { p.GroupId, p.CreatedAt });
            entity.HasIndex(p => new { p.ToUserId, p.IdempotencyKey }).IsUnique();
            entity.HasOne(p => p.Group)
                .WithMany()
                .HasForeignKey(p => p.GroupId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.FromUser)
                .WithMany()
                .HasForeignKey(p => p.FromUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.ToUser)
                .WithMany()
                .HasForeignKey(p => p.ToUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<GroceryList>(entity =>
        {
            entity.HasIndex(l => l.GroupId)
                .IsUnique()
                .HasFilter("\"ClosedAt\" IS NULL");
            entity.HasIndex(l => new { l.GroupId, l.CreatedAt });
            entity.HasOne(l => l.Group)
                .WithMany()
                .HasForeignKey(l => l.GroupId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(l => l.ClosedByUser)
                .WithMany()
                .HasForeignKey(l => l.ClosedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<GroceryItem>(entity =>
        {
            entity.Property(i => i.Name).IsRequired().HasMaxLength(100);
            entity.Property(i => i.DuplicateKey).IsRequired().HasMaxLength(100);
            entity.Property(i => i.Quantity).HasMaxLength(30);
            entity.Property(i => i.AddedByUserId).IsRequired();
            entity.HasIndex(i => new { i.ListId, i.DuplicateKey }).IsUnique();
            entity.HasIndex(i => new { i.ListId, i.Category });
            entity.HasOne(i => i.List)
                .WithMany(l => l.Items)
                .HasForeignKey(i => i.ListId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(i => i.Group)
                .WithMany()
                .HasForeignKey(i => i.GroupId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(i => i.AddedByUser)
                .WithMany()
                .HasForeignKey(i => i.AddedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(i => i.CheckedByUser)
                .WithMany()
                .HasForeignKey(i => i.CheckedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Group>().HasQueryFilter(g => CurrentGroupId != null && g.Id == CurrentGroupId);
        builder.Entity<Bill>().HasQueryFilter(b => CurrentGroupId != null && b.GroupId == CurrentGroupId);
        builder.Entity<BillMember>().HasQueryFilter(m => CurrentGroupId != null && m.Bill.GroupId == CurrentGroupId);
        builder.Entity<BillItem>().HasQueryFilter(i => CurrentGroupId != null && i.Bill.GroupId == CurrentGroupId);
        builder.Entity<ItemShare>().HasQueryFilter(s => CurrentGroupId != null && s.BillItem.Bill.GroupId == CurrentGroupId);
        builder.Entity<Payment>().HasQueryFilter(p => CurrentGroupId != null && p.GroupId == CurrentGroupId);
        builder.Entity<GroceryList>().HasQueryFilter(l => CurrentGroupId != null && l.GroupId == CurrentGroupId);
        builder.Entity<GroceryItem>().HasQueryFilter(i => CurrentGroupId != null && i.GroupId == CurrentGroupId);
    }
}