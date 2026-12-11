using Synapse.Blocks.Api.Students;
using Synapse.Blocks.Evaluator;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace Synapse.Blocks.Api.Tests.Infrastructure;

public sealed class ApiWebApplicationFactory(
    string connectionString,
    string bootstrapEmail = "admin@example.test",
    string bootstrapPassword = "Admin-password-123!",
    Func<HttpMessageHandler, HttpMessageHandler>? evaluatorTransport = null) : WebApplicationFactory<Program>
{
    private readonly WebApplicationFactory<EvaluatorProgram> _evaluator = new();

    public ConcurrentQueue<string> CapturedLogs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.AddHttpClient(nameof(ProgramEvaluatorClient)).ConfigurePrimaryHttpMessageHandler(() =>
            {
                var transport = _evaluator.Server.CreateHandler();
                return evaluatorTransport?.Invoke(transport) ?? transport;
            });
        });
        builder.ConfigureLogging(logging => logging.AddProvider(new CapturingLoggerProvider(CapturedLogs)));
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        builder.UseSetting("BootstrapAdmin:Email", bootstrapEmail);
        builder.UseSetting("BootstrapAdmin:Password", bootstrapPassword);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _evaluator.Dispose();
    }
}
