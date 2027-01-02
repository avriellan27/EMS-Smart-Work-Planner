using Microsoft.EntityFrameworkCore;
namespace EMServices.api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddControllers();
            builder.Services.AddSingleton<EMServices.Api.Services.Today.ITodaySampleTaskSource, EMServices.Api.Services.Today.StubTodaySampleTaskSource>();
            builder.Services.AddSingleton<EMServices.Api.Services.Today.IPlanOrderStore, EMServices.Api.Services.Today.InMemoryPlanOrderStore>();
            builder.Services.AddSingleton<EMServices.Api.Services.Today.DailyPlanBuilder>(_ => new(new EMServices.Api.Services.Today.PlanSettings()));
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddScoped<EMServices.Api.Services.IOpsAlertStore, EMServices.Api.Services.EfOpsAlertStore>();
            builder.Services.AddSingleton<EMServices.Api.Services.ITaskCreator, EMServices.Api.Services.SampleTaskCreator>();
            builder.Services.AddScoped<EMServices.Api.Services.IOfficerDirectory, EMServices.Api.Services.SampleOfficerDirectory>();
            builder.Services.AddSingleton<EMServices.Api.Services.ICurrentUser, EMServices.Api.Services.SampleCurrentUser>();
            builder.Services.AddScoped<EMServices.Api.Services.IActivityLogger, EMServices.Api.Services.AccountActivityLogger>();
            builder.Services.AddScoped<EMServices.Api.Services.IOpsAlertService, EMServices.Api.Services.OpsAlertService>();
            if (builder.Environment.IsDevelopment())
            {
                builder.Services.AddHostedService<EMServices.Api.Services.DemoAlertGenerator>();
            }

            // Shared database (Faith): SQLite file at EMServices.api/App_Data/ems.db
            var dbFolder = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
            Directory.CreateDirectory(dbFolder);
            builder.Services.AddDbContext<EMServices.Api.Data.EmsDbContext>(o =>
                o.UseSqlite($"Data Source={Path.Combine(dbFolder, "ems.db")}"));
            builder.Services.AddScoped<EMServices.Api.Services.Accounts.AccountService>();
            builder.Services.AddScoped<EMServices.Api.Services.Insights.IInsightsDataSource, EMServices.Api.Services.Insights.SampleInsightsDataSource>();
            builder.Services.AddSingleton<EMServices.Api.Services.Insights.IInsightsSuggestionStore, EMServices.Api.Services.Insights.InMemoryInsightsSuggestionStore>();
            builder.Services.AddScoped<EMServices.Api.Services.Insights.InsightsService>();
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            var app = builder.Build();

            // Create the database and sample accounts on first run
            using (var scope = app.Services.CreateScope())
            {
                EMServices.Api.Data.DemoData.EnsureReady(scope.ServiceProvider.GetRequiredService<EMServices.Api.Data.EmsDbContext>());
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}