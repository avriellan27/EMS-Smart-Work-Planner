namespace EMServices.Web
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddRazorPages();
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
            app.UseAuthorization();
            app.MapStaticAssets();
            app.MapRazorPages().WithStaticAssets();
            app.Run();
        }
    }
}
