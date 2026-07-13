using System.Text;
using IPMS.BAL.IService;
using IPMS.DAL.IRepository;
using IPMS.DAL.Repository;
using IPMS.DAL.Data;
using IPMS.Middlewares;


using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;


namespace IPMS;


public class Program
{
    public static async Task Main(string[] args)
    {

        var builder = WebApplication.CreateBuilder(args);



        builder.Services.AddControllers();


        builder.Services.AddOpenApi();



        builder.Services.AddRouting(options =>
        {
            options.LowercaseUrls = true;
        });



 
        builder.Services.AddDbContext<AppDbContext>(
            options =>
            {
                options.UseSqlServer(
                    builder.Configuration
                        .GetConnectionString(
                            "DefaultConnection"
                        )
                );
            }
        );





        builder.Services.AddScoped<IAuthRepository, AuthRepository>();



        builder.Services.AddScoped<IAuthService, AuthService>();



        builder.Services
            .AddAuthentication(
                JwtBearerDefaults.AuthenticationScheme
            )
            .AddJwtBearer(options =>
            {

                options.TokenValidationParameters =
                    new TokenValidationParameters
                    {

                        ValidateIssuer = true,

                        ValidIssuer =
                            builder.Configuration[
                                "AppSettings:Issuer"
                            ],



                        ValidateAudience = true,

                        ValidAudience =
                            builder.Configuration[
                                "AppSettings:Audience"
                            ],



                        ValidateLifetime = true,



                        ValidateIssuerSigningKey = true,

                        IssuerSigningKey =
                            new SymmetricSecurityKey(
                                Encoding.UTF8.GetBytes(
                                    builder.Configuration[
                                        "AppSettings:Token"
                                    ]!
                                )
                            )
                    };
            });



        builder.Services.AddAuthorization();



        var app = builder.Build();

        using(var scope = app.Services.CreateScope())
        {
            var services = scope.ServiceProvider;


            var db =
                services.GetRequiredService<AppDbContext>();


            await db.Database.MigrateAsync();


            await RoleSeeder.SeedAsync(db);
        }


        if(app.Environment.IsDevelopment())
        {
            app.MapOpenApi();

            app.MapScalarApiReference();
        }



        app.UseHttpsRedirection();



        app.UseAuthentication();



        app.UseMiddleware<SessionValidationMiddleware>();



        app.UseAuthorization();



        app.MapControllers();



        app.Run();
    }
}