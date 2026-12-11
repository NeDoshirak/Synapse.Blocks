using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Synapse.Blocks.Api.Data;
using Synapse.Blocks.Api.Tests.Infrastructure;
using Synapse.Blocks.Api.Tests.Students;

namespace Synapse.Blocks.Api.Tests.Evaluation;

public sealed class EvaluatorRecoveryTests(PostgreSqlFixture postgres) : IClassFixture<PostgreSqlFixture>
{
    [Theory]
    [InlineData("offline")]
    [InlineData("invalid-json")]
    [InlineData("missing-tests")]
    public async Task Failed_evaluator_returns_503_without_saving_a_result_and_retry_completes_the_attempt(string failure)
    {
        using var factory = new ApiWebApplicationFactory(postgres.ConnectionString,
            evaluatorTransport: transport => new FailFirstEvaluation(transport, failure));
        using var teacher = await TeacherTestClients.CreateAsync(factory);
        var (token, versions) = await StudentTestSupport.CreatePublishedCaseAsync(teacher, StudentTestSupport.Level("Echo", "7", "7"));
        using var student = await StudentTestSupport.CreateStudentClientAsync(factory);
        await StudentTestSupport.JoinAsync(student, token, "Eva");
        var attemptId = await StudentTestSupport.StartAttemptAsync(student, token);
        var url = $"/api/student/cases/{token}/attempts/{attemptId}/levels/{versions[0]}/evaluate";
        var program = StudentTestSupport.IdentityProgram();

        var outage = await student.PostAsJsonAsync(url, program);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, outage.StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.False(await db.AttemptLevelResults.AnyAsync(result => result.AttemptId == attemptId));
            Assert.Equal("InProgress", (await db.Attempts.SingleAsync(a => a.Id == attemptId)).Status);
        }

        var retry = await student.PostAsJsonAsync(url, program);
        retry.EnsureSuccessStatusCode();
        var result = await retry.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(result.GetProperty("attemptCompleted").GetBoolean());
        using var fresh = factory.Services.CreateScope();
        var verified = fresh.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True((await verified.AttemptLevelResults.SingleAsync(r => r.AttemptId == attemptId)).Completed);
        Assert.Equal("Completed", (await verified.Attempts.SingleAsync(a => a.Id == attemptId)).Status);
    }

    [Fact]
    public async Task Public_result_metadata_comes_from_the_pinned_level()
    {
        using var factory = new ApiWebApplicationFactory(postgres.ConnectionString,
            evaluatorTransport: transport => new StaleMetadata(transport));
        using var teacher = await TeacherTestClients.CreateAsync(factory);
        var (token, versions) = await StudentTestSupport.CreatePublishedCaseAsync(teacher, StudentTestSupport.Level("Echo", "7", "7"));
        using var student = await StudentTestSupport.CreateStudentClientAsync(factory);
        await StudentTestSupport.JoinAsync(student, token, "Eva");
        var attemptId = await StudentTestSupport.StartAttemptAsync(student, token);
        var response = await student.PostAsJsonAsync($"/api/student/cases/{token}/attempts/{attemptId}/levels/{versions[0]}/evaluate",
            StudentTestSupport.IdentityProgram());
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var result = Assert.Single(payload.GetProperty("publicTestResults").EnumerateArray());
        Assert.Equal("public-check", result.GetProperty("name").GetString());
        Assert.Equal("7", result.GetProperty("input").GetString());
        Assert.Equal("7", result.GetProperty("expected").GetString());
        Assert.Equal("7", result.GetProperty("actual").GetString());
    }

    private sealed class StaleMetadata(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var response = await base.SendAsync(request, ct);
            if (request.RequestUri?.AbsolutePath == "/evaluate")
            {
                using var original = response.Content;
                var results = await original.ReadFromJsonAsync<List<Synapse.Blocks.Evaluation.EvaluationResult>>(ct);
                response.Content = JsonContent.Create(results!.Select(r => r with { Name = "stale", Input = "stale", Expected = "stale" }));
            }
            return response;
        }
    }

    private sealed class FailFirstEvaluation(HttpMessageHandler inner, string failure) : DelegatingHandler(inner)
    {
        private int _requests;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri?.AbsolutePath == "/evaluate" && Interlocked.Increment(ref _requests) == 1)
            {
                if (failure == "offline") throw new HttpRequestException("Simulated unavailable evaluator");
                var body = failure == "invalid-json" ? "malformed" : "[]";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                    { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") });
            }
            return base.SendAsync(request, ct);
        }
    }
}
