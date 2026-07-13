using IPMS.DAL.Data;
using IPMS.DTO.Entities;
using Microsoft.EntityFrameworkCore;

public static class RoleSeeder
{
    public static async Task SeedAsync(
        AppDbContext context)
    {
        string[] roles =
        [
            "Customer",
            "Admin",
            "InsuranceAgent",
            "Underwriter"
        ];


        foreach(var roleName in roles)
        {
            bool exists =
                await context.Roles
                    .AnyAsync(
                        r => r.Name == roleName
                    );


            if(!exists)
            {
                context.Roles.Add(
                    new Role
                    {
                        Name = roleName
                    }
                );
            }
        }


        await context.SaveChangesAsync();
    }

    // internal static async Task SeedAsync(AppDbContext db)
    // {
    //     throw new NotImplementedException();
    // }
}