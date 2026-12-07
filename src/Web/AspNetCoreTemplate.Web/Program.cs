namespace AspNetCoreTemplate.Web
{
    using System.Reflection;

    using AspNetCoreTemplate.Data;
    using AspNetCoreTemplate.Data.Common;
    using AspNetCoreTemplate.Data.Common.Repositories;
    using AspNetCoreTemplate.Data.Models;
    using AspNetCoreTemplate.Data.Repositories;
    using AspNetCoreTemplate.Data.Seeding;
    using AspNetCoreTemplate.Services.Data;
    using AspNetCoreTemplate.Services.Mapping;
    using AspNetCoreTemplate.Services.Messaging;
    using AspNetCoreTemplate.Web.ViewModels;

    using Microsoft.AspNetCore.Builder;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Diagnostics;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;

    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            ConfigureServices(builder.Services, builder.Configuration);
            var app = builder.Build();
            Configure(app);
            app.Run();
        }

        private static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
        {
            // AddDefaultIdentity sets IdentityOptions.Stores.MaxLengthForKeys to 128, which IdentityDbContext reads
            // from the application services. The design-time factory that dotnet ef uses has no such services, so
            // the migrations keep the default nvarchar(450) keys and the runtime model never matches them exactly.
            // The difference is harmless, but Migrate() would throw PendingModelChangesWarning, so it is ignored.
            services.AddDbContext<ApplicationDbContext>(
                options => options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection"),
                    sqlOptions => sqlOptions.CommandTimeout(180))
                .ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning)));

            services.AddDefaultIdentity<ApplicationUser>(IdentityOptionsProvider.GetIdentityOptions)
                .AddRoles<ApplicationRole>().AddEntityFrameworkStores<ApplicationDbContext>();

            services.Configure<CookiePolicyOptions>(
                options =>
                {
                    options.CheckConsentNeeded = context => true;
                    options.MinimumSameSitePolicy = SameSiteMode.None;
                });

            // TempData lives in a cookie, and the cookie policy drops non-essential cookies until the cookie consent
            // banner is accepted, which would silently lose messages such as the Identity UI status messages.
            services.Configure<CookieTempDataProviderOptions>(
                options =>
                {
                    options.Cookie.IsEssential = true;
                });

            services.AddControllersWithViews(
                options =>
                {
                    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
                });
            services.AddRazorPages();
            services.AddDatabaseDeveloperPageExceptionFilter();

            services.AddSingleton(configuration);

            // WebOptimizer (bundling and minification)
            services.AddWebOptimizer(
                pipeline =>
                {
                    pipeline.AddCssBundle("/css/site.min.css", "css/site.css");
                    pipeline.AddJavaScriptBundle("/js/site.min.js", "js/site.js");

                    // The only jQuery 4 compatible jquery-validation-unobtrusive build is an unreleased
                    // upstream commit that ships no .min.js file (see libman.json), so minify it here.
                    pipeline.MinifyJsFiles("lib/jquery-validation-unobtrusive/dist/jquery.validate.unobtrusive.js");
                },
                options =>
                {
                    // site.js starts with comments only, which minify to an empty bundle. Without this
                    // WebOptimizer answers an empty bundle with 404 and the browser refuses the script.
                    options.AllowEmptyBundle = true;
                });

            // Data repositories
            services.AddScoped(typeof(IDeletableEntityRepository<>), typeof(EfDeletableEntityRepository<>));
            services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
            services.AddScoped<IDbQueryRunner, DbQueryRunner>();

            // Application services
            services.AddTransient<IEmailSender, NullMessageSender>();
            services.AddTransient<ISettingsService, SettingsService>();
        }

        private static void Configure(WebApplication app)
        {
            // Seed data on application startup
            using (var serviceScope = app.Services.CreateScope())
            {
                var dbContext = serviceScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                dbContext.Database.Migrate();
                new ApplicationDbContextSeeder().SeedAsync(dbContext, serviceScope.ServiceProvider).GetAwaiter().GetResult();
            }

            MappingConfig.RegisterMappings(typeof(ErrorViewModel).GetTypeInfo().Assembly);

            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            // Shows a page for responses without a body, such as 404 Not Found, and keeps their status code
            app.UseStatusCodePagesWithReExecute("/Home/HandleError", "?code={0}");

            app.UseHttpsRedirection();
            app.UseWebOptimizer();
            app.UseStaticFiles();
            app.UseCookiePolicy();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute("areaRoute", "{area:exists}/{controller=Home}/{action=Index}/{id?}");
            app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
            app.MapRazorPages();
        }
    }
}
