using Basket.Core;
using Basket.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Basket.Data;

public static class DemoSeeder
{
    private const string DemoGroupName = "Demo House";
    private const decimal HstPercent = 13m;

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var environment = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoSeeder");

        if (!environment.IsDevelopment())
        {
            return;
        }

        var remove = string.Equals(configuration["Demo:Remove"], "true", StringComparison.OrdinalIgnoreCase);
        if (remove)
        {
            await RemoveAsync(configuration, db, userManager, logger);
            return;
        }

        var seed = string.Equals(configuration["Demo:Seed"], "true", StringComparison.OrdinalIgnoreCase);
        if (!seed)
        {
            return;
        }

        var password = configuration["Demo:Password"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Demo seeding skipped: Demo:Password is missing.");
            return;
        }

        // IgnoreQueryFilters: seeder runs without a logged-in user and needs to see all houses.
        var existingGroup = await db.Groups.IgnoreQueryFilters().FirstOrDefaultAsync(g => g.Name == DemoGroupName);
        if (existingGroup != null)
        {
            return;
        }

        var group = new Group
        {
            Name = DemoGroupName,
            HstPercent = HstPercent
        };
        db.Groups.Add(group);
        await db.SaveChangesAsync();

        var maya = await CreateDemoUserAsync(userManager, "Maya", "maya@demo.invalid", password, group.Id, logger);
        var sam = await CreateDemoUserAsync(userManager, "Sam", "sam@demo.invalid", password, group.Id, logger);
        var jordan = await CreateDemoUserAsync(userManager, "Jordan", "jordan@demo.invalid", password, group.Id, logger);
        await CreateDemoUserAsync(userManager, "Riley", "riley@demo.invalid", password, group.Id, logger);

        var alex = await AttachTestUserAsync(configuration, userManager, group.Id, logger);
        if (maya == null || sam == null || jordan == null || alex == null)
        {
            logger.LogWarning("Demo seeding skipped: required demo users could not be prepared.");
            return;
        }

        var members = new[] { maya, alex, jordan, sam };

        var bill = new Bill
        {
            GroupId = group.Id,
            PayerUserId = maya.Id,
            StoreName = "Metro Market",
            PurchasedOn = new DateOnly(DateTime.UtcNow.Year, 12, 20),
            CreatedAt = DateTimeOffset.UtcNow,
            Status = BillStatus.Finalized,
            HstPercent = HstPercent,
            FinalizedAt = DateTimeOffset.UtcNow
        };

        foreach (var member in members)
        {
            bill.Members.Add(new BillMember
            {
                UserId = member.Id
            });
        }

        var itemDefs = new[]
        {
            new ItemDef("Oat Milk 2L", "OAT MILK 2L", 549, false, 1, 1, new[] { 1, 1, 1, 1 }),
            new ItemDef("Sourdough Loaf", "SOURDOUGH LOAF", 599, false, 1, 1, new[] { 1, 1, 1, 1 }),
            new ItemDef("Dishwasher Pods 32ct", "DISHWASHER PODS 32CT", 1699, true, 1, 1, new[] { 1, 1, 1, 1 }),
            new ItemDef("Kettle Chips Sea Salt", "KETTLE CHIPS SEA SALT", 475, true, 1, 1, new[] { 0, 1, 0, 0 }),
            new ItemDef("Sparkling Water 6-pack", "SPARKLING WATER 6PK", 749, true, 1, 6, new[] { 4, 2, 0, 0 }),
            new ItemDef("Fresh Greens", "FRESH GREENS", 417, false, 1, 1, new[] { 1, 1, 1, 1 })
        };

        var itemCents = itemDefs.Select(i => i.LineCents).ToArray();
        var hasHst = itemDefs.Select(i => i.HasHst).ToArray();
        var itemTaxes = TaxCalculator.AllocateBillTax(itemCents, hasHst, HstPercent, null);

        var receiptSubtotal = itemCents.Sum();
        var receiptTax = itemTaxes.Sum();
        bill.ReceiptSubtotalCents = receiptSubtotal;
        bill.ReceiptTaxCents = receiptTax;
        bill.ReceiptTotalCents = receiptSubtotal + receiptTax;

        for (var i = 0; i < itemDefs.Length; i++)
        {
            var def = itemDefs[i];
            var item = new BillItem
            {
                Position = i + 1,
                Name = def.Name,
                RawName = def.RawName,
                Quantity = def.Quantity,
                UnitsPerPack = def.UnitsPerPack,
                LineCents = def.LineCents,
                HasHst = def.HasHst
            };

            var shares = ItemSplitter.SplitItem(def.LineCents, itemTaxes[i], def.Units);
            for (var m = 0; m < members.Length; m++)
            {
                if (def.Units[m] <= 0)
                {
                    continue;
                }

                item.Shares.Add(new ItemShare
                {
                    UserId = members[m].Id,
                    Units = def.Units[m],
                    ItemCents = shares[m].ItemCents,
                    TaxCents = shares[m].TaxCents
                });
            }

            bill.Items.Add(item);
        }

        db.Bills.Add(bill);
        await db.SaveChangesAsync();

        await VerifyAsync(db, bill.Id, logger);
    }

    private static async Task<ApplicationUser?> CreateDemoUserAsync(
        UserManager<ApplicationUser> userManager,
        string displayName,
        string email,
        string password,
        int groupId,
        ILogger logger)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing != null)
        {
            return existing;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = displayName,
            GroupId = groupId
        };

        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            return user;
        }

        var errors = string.Join(", ", result.Errors.Select(e => e.Code));
        logger.LogWarning("Demo user seeding failed: {Errors}", errors);
        return null;
    }

    private static async Task<ApplicationUser?> AttachTestUserAsync(
        IConfiguration configuration,
        UserManager<ApplicationUser> userManager,
        int groupId,
        ILogger logger)
    {
        var testUserEmail = configuration["TestUser:Email"];
        if (string.IsNullOrWhiteSpace(testUserEmail))
        {
            logger.LogWarning("Demo seeding: TestUser:Email is missing; test user was not attached.");
            return null;
        }

        var testUser = await userManager.FindByEmailAsync(testUserEmail);
        if (testUser == null)
        {
            logger.LogWarning("Demo seeding: test user was not found; continuing without attaching it.");
            return null;
        }

        testUser.GroupId = groupId;
        testUser.DisplayName = "Alex";
        await userManager.UpdateAsync(testUser);
        return testUser;
    }

    private static async Task VerifyAsync(ApplicationDbContext db, int billId, ILogger logger)
    {
        // IgnoreQueryFilters: seeder runs without a logged-in user and needs to read the saved demo bill.
        var bill = await db.Bills
            .IgnoreQueryFilters()
            .Include(b => b.Items)
            .ThenInclude(i => i.Shares)
            .FirstOrDefaultAsync(b => b.Id == billId);

        if (bill == null)
        {
            logger.LogError("Demo seeding verification failed: bill not found.");
            return;
        }

        var orderedItems = bill.Items.OrderBy(i => i.Position).ToList();
        var itemCents = orderedItems.Select(i => i.LineCents).ToArray();
        var hasHst = orderedItems.Select(i => i.HasHst).ToArray();
        var expectedTaxes = TaxCalculator.AllocateBillTax(itemCents, hasHst, bill.HstPercent, null);

        for (var i = 0; i < orderedItems.Count; i++)
        {
            var item = orderedItems[i];
            var itemShareSum = item.Shares.Sum(s => s.ItemCents);
            var taxShareSum = item.Shares.Sum(s => s.TaxCents);

            if (itemShareSum != item.LineCents)
            {
                logger.LogError("Demo seeding verification failed: item {Position} item cents sum {Sum} != {Expected}.", item.Position, itemShareSum, item.LineCents);
            }

            if (taxShareSum != expectedTaxes[i])
            {
                logger.LogError("Demo seeding verification failed: item {Position} tax cents sum {Sum} != {Expected}.", item.Position, taxShareSum, expectedTaxes[i]);
            }
        }

        var billShareTotal = orderedItems.Sum(i => i.Shares.Sum(s => s.ItemCents + s.TaxCents));
        var receiptTotal = (bill.ReceiptSubtotalCents ?? 0) + (bill.ReceiptTaxCents ?? 0);
        if (bill.ReceiptTotalCents != receiptTotal)
        {
            logger.LogError("Demo seeding verification failed: receipt total {Total} != subtotal+tax {Expected}.", bill.ReceiptTotalCents, receiptTotal);
        }

        if (billShareTotal != bill.ReceiptTotalCents)
        {
            logger.LogError("Demo seeding verification failed: bill share total {Sum} != receipt total {Expected}.", billShareTotal, bill.ReceiptTotalCents);
        }
    }

    private static async Task RemoveAsync(
        IConfiguration configuration,
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        ILogger logger)
    {
        // IgnoreQueryFilters: seeder runs without a logged-in user and needs to see/remove demo-house data.
        var group = await db.Groups.IgnoreQueryFilters().FirstOrDefaultAsync(g => g.Name == DemoGroupName);
        if (group == null)
        {
            await DetachTestUserAsync(configuration, userManager);
            return;
        }

        var bills = await db.Bills.IgnoreQueryFilters().Where(b => b.GroupId == group.Id).ToListAsync();
        if (bills.Count > 0)
        {
            db.Bills.RemoveRange(bills);
            await db.SaveChangesAsync();
        }

        var demoEmails = new[] { "maya@demo.invalid", "sam@demo.invalid", "jordan@demo.invalid", "riley@demo.invalid" };
        foreach (var email in demoEmails)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user != null)
            {
                await userManager.DeleteAsync(user);
            }
        }

        // IgnoreQueryFilters: seeder runs without a logged-in user and needs to remove the demo house.
        var groupToRemove = await db.Groups.IgnoreQueryFilters().FirstOrDefaultAsync(g => g.Id == group.Id);
        if (groupToRemove != null)
        {
            db.Groups.Remove(groupToRemove);
            await db.SaveChangesAsync();
        }

        await DetachTestUserAsync(configuration, userManager);
        logger.LogInformation("Demo data removed.");
    }

    private static async Task DetachTestUserAsync(IConfiguration configuration, UserManager<ApplicationUser> userManager)
    {
        var testUserEmail = configuration["TestUser:Email"];
        if (string.IsNullOrWhiteSpace(testUserEmail))
        {
            return;
        }

        var testUser = await userManager.FindByEmailAsync(testUserEmail);
        if (testUser == null)
        {
            return;
        }

        if (testUser.GroupId != null)
        {
            testUser.GroupId = null;
            await userManager.UpdateAsync(testUser);
        }
    }

    private sealed record ItemDef(string Name, string RawName, int LineCents, bool HasHst, int Quantity, int UnitsPerPack, int[] Units);
}
