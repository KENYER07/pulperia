using Microsoft.AspNetCore.Identity;

namespace tienda.Infrastructure.Data.Seed
{
    public static class IdentitySeeder
    {
        public static async Task SeedRolesAsync(
            RoleManager<IdentityRole> roleManager)
        {
            string[] roles = { "Admin", "Vendedor" };

            foreach (var rol in roles)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    var resultado = await roleManager.CreateAsync(
                        new IdentityRole(rol));

                    if (!resultado.Succeeded)
                    {
                        var errores = string.Join(
                            " | ",
                            resultado.Errors.Select(e => e.Description));

                        throw new InvalidOperationException(
                            $"No se pudo crear el rol {rol}: {errores}");
                    }
                }
            }
        }
    }
}
