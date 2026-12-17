using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using PIEP.BLL.Interfaces;
using PIEP.BLL.Services;
using PIEP.DAL.Interfaces;
using PIEP.DAL.Repositories;
using PIEP.DAL.Seed;
using PIEP.DAL.Storage;
using PIEP.Web.Filters;
using PIEP.Web.Hubs;
using PIEP.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Render / container dynamic PORT binding (preserves launchSettings.json ports locally when PORT is unset)
var renderPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(renderPort) && int.TryParse(renderPort, out var parsedPort))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{parsedPort}");
}

// 1. Storage Configuration (/App_Data/*.json & /App_Data/Uploads/{ProposalId}/ — No Oracle dependency)
var appDataPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(Path.Combine(appDataPath, "Uploads"));
builder.Services.AddSingleton(new JsonStorageOptions { AppDataPath = appDataPath });
builder.Services.AddSingleton<PiepDataSeeder>();
builder.Services.AddSingleton<ILocalFileStorageHelper, LocalFileStorageHelper>();

// 2. PIEP.DAL Repositories (Thread-safe JsonFileStore<T> backed)
builder.Services.AddSingleton<IProposalRepository, JsonProposalRepository>();
builder.Services.AddSingleton<IQueryRepository, JsonQueryRepository>();
builder.Services.AddSingleton<IChatRepository, JsonChatRepository>();
builder.Services.AddSingleton<IDocumentRepository, JsonDocumentRepository>();
builder.Services.AddSingleton<IAuditRepository, JsonAuditRepository>();
builder.Services.AddSingleton<IBorrowerRepository, JsonBorrowerRepository>();

// 3. PIEP.BLL Services
builder.Services.AddSingleton<IDemoContextService, DemoContextService>();
builder.Services.AddScoped<IAuditAndEmailService, AuditAndEmailService>();
builder.Services.AddScoped<IBorrowerOnboardingService, BorrowerOnboardingService>();
builder.Services.AddScoped<IWorkflowService, WorkflowService>();
builder.Services.AddScoped<IQueryWorkflowService, QueryWorkflowService>();
builder.Services.AddScoped<IDocumentVaultService, DocumentVaultService>();
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();

// 4. Reverse Proxy / HTTPS Termination Support for Render Load Balancer
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// 5. PIEP.Web Infrastructure, Session, SignalR & Large Document Uploads (up to 200 MB)
builder.Services.AddSingleton<IDemoRoleAccessor, DemoRoleAccessor>();
builder.Services.AddScoped<PiepLayoutContextFilter>();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".PIEP.Session";
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = LocalFileStorageHelper.MaxFileSizeBytes; // 200 MB
    options.ValueLengthLimit = int.MaxValue;
    options.MultipartHeadersLengthLimit = int.MaxValue;
});

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = LocalFileStorageHelper.MaxFileSizeBytes; // 200 MB
});

builder.Services.AddSignalR(options =>
    {
        options.EnableDetailedErrors = builder.Environment.IsDevelopment();
        options.KeepAliveInterval = TimeSpan.FromSeconds(15);
        options.ClientTimeoutInterval = TimeSpan.FromSeconds(60);
    })
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.AddService<PiepLayoutContextFilter>();
})
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var app = builder.Build();

// Auto-seed /App_Data/*.json on first startup
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<PiepDataSeeder>();
    await seeder.SeedAsync();
}

// Must run before routing, auth, redirects, and SignalR so HTTPS scheme & client IP resolve behind Render proxy
app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseMiddleware<PiepExceptionMiddleware>();
app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30)
});
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapStaticAssets();
app.MapGet("/healthz", () => Results.Ok(new { status = "healthy" }));
app.MapHub<ProposalChatHub>("/hubs/proposalChat");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
