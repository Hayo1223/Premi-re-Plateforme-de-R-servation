using Microsoft.AspNetCore.Identity;

namespace ReservationApp.Data;

public static class DonneesInitiales
{
    public static async Task InitialiserAsync(IServiceProvider services, IConfiguration config)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var nomRole in new[] { "Admin", "Client" })
        {
            if (!await roleManager.RoleExistsAsync(nomRole))
            {
                await roleManager.CreateAsync(new IdentityRole(nomRole));
            }
        }

        var email = config["Admin:Email"];
        var motDePasse = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(motDePasse))
        {
            return;
        }

        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var admin = await userManager.FindByEmailAsync(email);

        if (admin is null)
        {
            admin = new IdentityUser { UserName = email, Email = email };
            var resultat = await userManager.CreateAsync(admin, motDePasse);

            if (!resultat.Succeeded)
            {
                var messages = string.Join(" ", resultat.Errors.Select(e => e.Description));
                throw new InvalidOperationException("Création de l'admin impossible : " + messages);
            }
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            await userManager.AddToRoleAsync(admin, "Admin");
        }
    }
}