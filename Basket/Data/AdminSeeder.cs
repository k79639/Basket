using Basket.Core;
using Basket.Models;
using Microsoft.AspNetCore.Identity;

namespace Basket.Data;

public static class AdminSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var environment = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AdminSeeder");

        await SeedAdminAsync(configuration, userManager, roleManager, logger);
        await SeedTestUserAsync(configuration, userManager, environment, logger);
    }

    private static async Task SeedAdminAsync(
        IConfiguration configuration,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ILogger logger)
    {
        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Admin seeding skipped: Admin:Email or Admin:Password is missing.");
            return;
        }

        const string adminRole = "Admin";
        if (!await roleManager.RoleExistsAsync(adminRole))
        {
            await roleManager.CreateAsync(new IdentityRole(adminRole));
        }

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser == null)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(user, adminRole);
                existingUser = user;
            }
            else
            {
                logger.LogWarning("Admin seeding failed: could not create the admin user.");
                return;
            }
        }

        await EnsureDisplayNameAsync(userManager, existingUser, email);
    }

    private static async Task SeedTestUserAsync(
        IConfiguration configuration,
        UserManager<ApplicationUser> userManager,
        IHostEnvironment environment,
        ILogger logger)
    {
        if (!environment.IsDevelopment())
        {
            return;
        }

        var email = configuration["TestUser:Email"];
        var password = configuration["TestUser:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser == null)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Code));
                logger.LogWarning("Test user seeding failed: {Errors}", errors);
                return;
            }

            existingUser = user;
        }

        await EnsureDisplayNameAsync(userManager, existingUser, email);
    }

    private static async Task EnsureDisplayNameAsync(UserManager<ApplicationUser> userManager, ApplicationUser user, string email)
    {
        if (!string.IsNullOrWhiteSpace(user.DisplayName))
        {
            return;
        }

        user.DisplayName = NameHelper.DisplayOrEmailName(null, email);
        await userManager.UpdateAsync(user);
    }
}
