
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using Watches.Areas.Admin.Localization;
using Watches.Data;

namespace Watches
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Dashboard texts in English or Arabic: model labels, validation
            // and model-binding messages go through AdminLang (see Areas/Admin/Localization).
            builder.Services.AddLocalization();
            builder.Services.AddControllersWithViews(options =>
                {
                    var m = options.ModelBindingMessageProvider;
                    m.SetValueMustNotBeNullAccessor(_ => AdminLang.T("This field is required."));
                    m.SetMissingBindRequiredValueAccessor(name => AdminLang.T("A value for '{0}' was not provided.", name));
                    m.SetAttemptedValueIsInvalidAccessor((value, name) => AdminLang.T("The value '{0}' is not valid for {1}.", value, name));
                    m.SetUnknownValueIsInvalidAccessor(name => AdminLang.T("The value entered for {0} is not valid.", name));
                    m.SetValueIsInvalidAccessor(value => AdminLang.T("The value '{0}' is not valid.", value));
                    m.SetValueMustBeANumberAccessor(name => AdminLang.T("{0} must be a number.", name));
                    m.SetNonPropertyValueMustBeANumberAccessor(() => AdminLang.T("Enter a number."));
                })
                .AddDataAnnotationsLocalization(options =>
                    options.DataAnnotationLocalizerProvider = (_, _) => AdminStringLocalizer.Instance);

            builder.Services.AddDbContext<StoreDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("con")));

            builder.Services.AddIdentity<IdentityUser, IdentityRole>()
                .AddEntityFrameworkStores<StoreDbContext>()
                .AddDefaultTokenProviders()
                .AddErrorDescriber<AdminIdentityErrors>();

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Admin/Account/Login";
                options.AccessDeniedPath = "/Admin/Account/AccessDenied";
            });

            // Re-check signed-in users every minute, so a user who is blocked or
            // deleted in Admin > Users loses access quickly (default is 30 min).
            builder.Services.Configure<SecurityStampValidatorOptions>(options =>
                options.ValidationInterval = TimeSpan.FromMinutes(1));

            // Store: settings from appsettings.json "Store" + shopping cart
            builder.Services.Configure<Watches.Services.StoreSettings>(
                builder.Configuration.GetSection("Store"));
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<Watches.Services.CartService>();
            builder.Services.AddScoped<Watches.Services.ImageStorage>();

            builder.Services.AddRouting(options => options.LowercaseUrls = true);

            var app = builder.Build();

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            // Dashboard language: the "admin_lang" cookie (set from the header
            // button) switches every /Admin page to Arabic, right-to-left.
            app.Use((ctx, next) =>
            {
                if (ctx.Request.Path.StartsWithSegments("/Admin") &&
                    ctx.Request.Cookies[AdminLang.Cookie] == "ar")
                {
                    System.Globalization.CultureInfo.CurrentUICulture = AdminLang.Arabic;
                }
                return next();
            });

            // Store error pages (page not found …) for every URL outside /Admin
            app.UseWhen(
                ctx => !ctx.Request.Path.StartsWithSegments("/Admin"),
                store => store.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}"));

            // Dashboard error pages: /Admin/Errors/404, /Admin/Errors/500 ...
            app.UseWhen(
                ctx => ctx.Request.Path.StartsWithSegments("/Admin"),
                admin =>
                {
                    if (!app.Environment.IsDevelopment())
                    {
                        admin.UseExceptionHandler("/Admin/Errors/500");
                    }
                    admin.UseStatusCodePagesWithReExecute("/Admin/Errors/{0}");
                });

            app.UseStaticFiles(new StaticFileOptions
            {
                // let browsers cache images, css and js for a week
                OnPrepareResponse = ctx =>
                    ctx.Context.Response.Headers.CacheControl = "public,max-age=604800"
            });

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            // Create or update Admin account
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;

                var userManager =
                    services.GetRequiredService<UserManager<IdentityUser>>();

                var roleManager =
                    services.GetRequiredService<RoleManager<IdentityRole>>();

                string roleName = "Admin";

                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(
                        new IdentityRole(roleName));
                }

                string adminUserName = "admin";
                string adminPassword = "Admin@123";

                var admin = await userManager.FindByNameAsync(adminUserName);

                // Create the default admin only when there is no admin at all
                // (so renaming "admin" in Settings does not create a new one).
                var hasAnyAdmin =
                    (await userManager.GetUsersInRoleAsync(roleName)).Any();

                if (admin == null && hasAnyAdmin)
                {
                    admin = (await userManager.GetUsersInRoleAsync(roleName)).First();
                }

                if (admin == null)
                {
                    admin = new IdentityUser
                    {
                        UserName = adminUserName
                    };

                    var createResult = await userManager.CreateAsync(
                        admin, adminPassword);

                    if (!createResult.Succeeded)
                    {
                        throw new Exception(string.Join(", ",
                            createResult.Errors.Select(e => e.Description)));
                    }
                }
                // Note: the password of an existing admin is no longer reset on
                // every start, so a password changed in Admin > Settings is kept.

                // Ensure Admin role is assigned
                if (!await userManager.IsInRoleAsync(admin, roleName))
                {
                    await userManager.AddToRoleAsync(admin, roleName);
                }
            }

            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
