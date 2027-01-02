using System.Security.Claims;
using EMServices.Web.Models.Auth;
using EMServices.Web.Services.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace EMServices.Web
{
    public class Program
    {
        private const int IdleMinutes = 5; // signed out after 5 minutes with no activity

        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ---------- Who can open which page (Faith: sign in and access control) ----------
            builder.Services.AddRazorPages(o =>
            {
                o.Conventions.AuthorizeFolder("/");                        // every page needs sign in...
                o.Conventions.AllowAnonymousToPage("/Auth/Index");         // ...except the sign in pages
                o.Conventions.AllowAnonymousToPage("/Auth/Verify");
                o.Conventions.AllowAnonymousToPage("/Auth/Register");
                o.Conventions.AllowAnonymousToPage("/Auth/ForgotPassword");
                o.Conventions.AllowAnonymousToPage("/Auth/SignOut");       // idle sign out can arrive after the cookie expired
                o.Conventions.AllowAnonymousToPage("/Error");

                // Daily work pages: officers and supervisors, not admin
                foreach (var folder in new[] { "/Today", "/Planner", "/Tasks", "/WeekView", "/Buddy", "/OpsCentre", "/Insights" })
                    o.Conventions.AuthorizeFolder(folder, "Staff");

                o.Conventions.AuthorizeFolder("/Officers", "Supervisor");   // manage officers
                o.Conventions.AuthorizeFolder("/Admin", "Admin");           // fix accounts
                o.Conventions.AuthorizeFolder("/ActivityLog", "ActivityLog");
            });

            builder.Services.AddAuthorization(o =>
            {
                o.AddPolicy("Staff", p => p.RequireRole(Roles.Officer, Roles.Supervisor));
                o.AddPolicy("Supervisor", p => p.RequireRole(Roles.Supervisor));
                o.AddPolicy("Admin", p => p.RequireRole(Roles.Admin));
                o.AddPolicy("ActivityLog", p => p.RequireRole(Roles.Supervisor, Roles.Admin));
            });

            builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(o =>
                {
                    o.LoginPath = "/Auth/Index";
                    o.AccessDeniedPath = "/Auth/AccessDenied";
                    o.Cookie.Name = "ems.auth";
                    o.Cookie.HttpOnly = true;
                    o.ExpireTimeSpan = TimeSpan.FromMinutes(IdleMinutes);
                    o.SlidingExpiration = true;
                    // Every request: load the account from the API. If it was deleted or its role changed, sign that person out.
                    o.Events.OnValidatePrincipal = async ctx =>
                    {
                        var api = ctx.HttpContext.RequestServices.GetRequiredService<AccountApiClient>();
                        var principal = ctx.Principal!;
                        var acc = await api.GetAsync(int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!));
                        if (acc is null || acc.Role != principal.FindFirstValue(ClaimTypes.Role))
                        {
                            ctx.RejectPrincipal();
                            await ctx.HttpContext.SignOutAsync();
                            return;
                        }
                        ctx.HttpContext.Items[CurrentUserService.ItemKey] = acc; // used by the header
                    };
                });

            // Session holds the 6 digit code between the sign in and verify steps.
            builder.Services.AddSession(o =>
            {
                o.IdleTimeout = TimeSpan.FromMinutes(10);
                o.Cookie.HttpOnly = true;
                o.Cookie.IsEssential = true;
            });

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddHttpClient<AccountApiClient>(client =>
            {
                client.BaseAddress = new Uri(builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5252/");
            });
            builder.Services.AddScoped<Services.Stubs.ICurrentUserService, CurrentUserService>();
            builder.Services.AddScoped<CurrentUserService>();

            builder.Services.AddHttpClient<Services.InsightsApiClient>(client =>
            {
                client.BaseAddress = new Uri(builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5252/");
            });
            builder.Services.AddHttpClient<Services.Today.TodayApiClient>(client =>
            {
                client.BaseAddress = new Uri(builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5252/");
            });
            builder.Services.AddHttpClient<Services.OpsCentreApiClient>(client =>
            {
                client.BaseAddress = new Uri(builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5252/");
            });
            builder.Services.AddSingleton<Services.Stubs.ICurrentUserService, Services.Stubs.StubCurrentUserService>();
            builder.Services.AddSingleton<Services.Stubs.INotificationBadgeService, Services.Stubs.StubNotificationBadgeService>();

            var app = builder.Build();

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();
            app.UseSession();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapStaticAssets();

            // Called by "Stay signed in" on the idle warning to refresh the cookie
            app.MapGet("/keep-alive", () => Results.NoContent()).RequireAuthorization();

            app.MapRazorPages().WithStaticAssets();
            app.Run();
        }
    }
}
