using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Synapse.Blocks.Api.Auth;
using Synapse.Blocks.Api.Cases;
using Synapse.Blocks.Api.Data;
using Synapse.Blocks.Api.Endpoints;
using Synapse.Blocks.Api.FactoryLevels;
using Synapse.Blocks.Api.Levels;
using Synapse.Blocks.Api.MarkdownPages;
using Synapse.Blocks.Api.Operations;
using Synapse.Blocks.Api.Reports;
using Synapse.Blocks.Api.Health;
using Synapse.Blocks.Api.Students;
using Synapse.Blocks.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var secureCookies = builder.Configuration.GetValue<bool?>("Cookie:Secure") ?? builder.Environment.IsProduction();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo("/root/.aspnet/DataProtection-Keys"))
    .SetApplicationName("Synapse.Blocks");
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 12;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "synapse.teacher";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = secureCookies ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
    options.SlidingExpiration = true;
    options.LoginPath = "/api/auth/sign-in";
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization(options =>
    options.AddPolicy("ActiveMfa", policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new ActiveMfaRequirement())));
builder.Services.AddScoped<IAuthorizationHandler, ActiveMfaHandler>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth-attempts", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 60,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
    options.Cookie.Name = "synapse.csrf";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = secureCookies ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
});
builder.Services.Configure<FormOptions>(options =>
    options.MultipartBodyLengthLimit = MarkdownAssetService.MaximumAssetBytes + 256 * 1024);
builder.Services.AddScoped<InvitationService>();
builder.Services.AddScoped<PlatformAuditEventService>();
builder.Services.AddScoped<TeacherAccountService>();
builder.Services.AddScoped<AuthenticatorService>();
builder.Services.AddSingleton<LevelDefinitionValidator>();
builder.Services.AddSingleton<FactorySimulator>();
builder.Services.AddSingleton<FactoryLevelDefinitionValidator>();
builder.Services.AddScoped<LevelService>();
builder.Services.AddScoped<FactoryLevelService>();
builder.Services.AddScoped<FactoryDemoCaseSeeder>();
builder.Services.AddScoped<CaseService>();
builder.Services.AddScoped<PlatformCaseService>();
builder.Services.AddScoped<ShareLinkService>();
builder.Services.AddScoped<AttemptService>();
builder.Services.AddScoped<ProgramEvaluationService>();
builder.Services.AddScoped<FactoryEvaluationService>();
builder.Services.AddScoped<CaseArchiveService>();
builder.Services.AddScoped<CaseReportService>();
builder.Services.AddScoped<MarkdownPageService>();
builder.Services.AddScoped<MarkdownAssetService>();
builder.Services.AddSingleton<MarkdownRenderer>();
builder.Services.AddScoped<MarkdownDemoSeeder>();
builder.Services.AddSingleton<BlockProgramRunner>();
builder.Services.AddHostedService<BootstrapPlatformAdmin>();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>(name: "postgres")
    .AddCheck<DatabaseMigrationHealthCheck>("migrations");

var app = builder.Build();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Name is "postgres" or "migrations"
});
app.MapAuthEndpoints();
app.MapPlatformAdminEndpoints();
app.MapTeacherLevelEndpoints();
app.MapTeacherFactoryLevelEndpoints();
app.MapTeacherCaseEndpoints();
app.MapPlatformCaseEndpoints();
app.MapStudentCaseEndpoints();
app.MapStudentAttemptEndpoints();
app.MapTeacherReportEndpoints();
app.MapTeacherMarkdownPageEndpoints();
app.MapPlatformMarkdownPageEndpoints();

app.Run();

public partial class Program;
