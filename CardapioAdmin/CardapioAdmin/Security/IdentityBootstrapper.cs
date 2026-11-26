using System.ComponentModel.DataAnnotations;
using CardapioAdmin.Data;
using CardapioAdmin.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CardapioAdmin.Security;

public static class IdentityBootstrapper
{
    public static async Task CreateFirstAdministratorAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        var storeName = GetRequiredSetting(configuration, "Bootstrap:Loja:Nome");
        var storeSlug = GetRequiredSetting(configuration, "Bootstrap:Loja:Slug");
        var administratorName = GetRequiredSetting(configuration, "Bootstrap:Admin:Nome");
        var administratorEmail = GetRequiredSetting(configuration, "Bootstrap:Admin:Email");
        var administratorPassword = GetRequiredSetting(configuration, "Bootstrap:Admin:Senha");

        var proposedStore = new Loja
        {
            Nome = storeName,
            Slug = storeSlug
        };
        var validationResults = new List<ValidationResult>();
        if (!Validator.TryValidateObject(
            proposedStore,
            new ValidationContext(proposedStore),
            validationResults,
            validateAllProperties: true))
        {
            throw new InvalidOperationException(
                $"Invalid initial store configuration: {string.Join("; ", validationResults.Select(result => result.ErrorMessage))}");
        }

        await using var scope = services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();

        await using var transaction = await database.Database.BeginTransactionAsync();

        if (await userManager.Users.AnyAsync())
        {
            throw new InvalidOperationException(
                "Bootstrap is restricted to an installation with no users.");
        }

        var store = await database.Lojas.SingleOrDefaultAsync(loja => loja.Slug == storeSlug);
        if (store is null)
        {
            if (await database.Lojas.AnyAsync())
            {
                throw new InvalidOperationException(
                    "The configured slug does not match an existing store. Bootstrap will not create another store.");
            }

            store = proposedStore;
            database.Lojas.Add(store);
            await database.SaveChangesAsync();
        }
        else if (!store.Ativa)
        {
            throw new InvalidOperationException(
                "The configured store is inactive and cannot receive the initial administrator.");
        }

        foreach (var roleName in new[]
                 {
                     AdminRoles.SystemAdministrator,
                     AdminRoles.StoreAdministrator
                 })
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var roleResult = await roleManager.CreateAsync(new IdentityRole<int>(roleName));
            EnsureSucceeded(roleResult, "Could not create an administrative role");
        }

        var administrator = new ApplicationUser
        {
            Nome = administratorName,
            UserName = administratorEmail,
            Email = administratorEmail,
            EmailConfirmed = true,
            LojaId = store.Id
        };

        var createResult = await userManager.CreateAsync(administrator, administratorPassword);
        EnsureSucceeded(createResult, "Could not create the initial administrator");

        var addRoleResult = await userManager.AddToRoleAsync(
            administrator,
            AdminRoles.SystemAdministrator);
        EnsureSucceeded(addRoleResult, "Could not assign the system administrator role");

        await transaction.CommitAsync();
    }

    private static string GetRequiredSetting(IConfiguration configuration, string key)
    {
        var value = configuration[key];
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Configuration value '{key}' is required for the explicit administrator bootstrap command.");
        }

        return value;
    }

    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"{message}: {errors}");
        }
    }
}
