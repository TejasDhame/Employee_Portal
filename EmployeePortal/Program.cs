using EmployeePortal.Data;
using EmployeePortal.Models;
using EmployeePortal.Data;
using EmployeePortal.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

internal class Program
{
    private static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("RequireHRorAdmin", policy => policy.RequireRole("Admin", "HR"));
            options.AddPolicy("RequireAdmin", policy => policy.RequireRole("Admin"));
        });


        builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.SignIn.RequireConfirmedAccount = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireUppercase = false;
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders()
        .AddDefaultUI();

        builder.Services.AddControllersWithViews().AddRazorRuntimeCompilation();

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("RequireHRorAdmin", policy => policy.RequireRole("Admin", "HR"));
        });

        var app = builder.Build();

        // Seed data
        using (var scope = app.Services.CreateScope())
        {
            await SeedData.InitializeAsync(scope.ServiceProvider);
        }

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");
        app.MapRazorPages();

        await app.RunAsync();
    }
}