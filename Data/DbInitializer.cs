using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;


namespace ProjectTracker.Data
{
    public class DbInitializer
    {
        public static async Task SeedAsync(IApplicationBuilder app)
        {
            using var scope = app.ApplicationServices.CreateScope();
            var roleMgr = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<Models.AppUser>>();
            var ctx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await ctx.Database.MigrateAsync();

            foreach (var r in new[] { "Admin", "User" })
            {
                if (!await roleMgr.RoleExistsAsync(r))
                {
                    await roleMgr.CreateAsync(new IdentityRole(r));
                }
            }
            var adminEmail = "admin@demo.com";
            var adminUser = await userMgr.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new Models.AppUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    DisplayName = "Administrator"
                };
                var result = await userMgr.CreateAsync(adminUser, "Admin@123");
                if (result.Succeeded)
                {
                    await userMgr.AddToRoleAsync(adminUser, "Admin");
                }
            }
        }
    }
}
