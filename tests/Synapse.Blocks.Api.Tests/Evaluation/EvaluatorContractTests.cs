using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Synapse.Blocks.Api.Tests.Students;
using Synapse.Blocks.Evaluation;
using Synapse.Blocks.Evaluator;
using Synapse.Blocks.Models;

namespace Synapse.Blocks.Api.Tests.Evaluation;

public sealed class EvaluatorContractTests : IClassFixture<WebApplicationFactory<EvaluatorProgram>>
{
    private readonly WebApplicationFactory<EvaluatorProgram> _factory;
    public EvaluatorContractTests(WebApplicationFactory<EvaluatorProgram> factory) => _factory = factory;

    [Fact]
    public async Task Evaluates_public_and_hidden_tests_in_order()
    {
        using var client = _factory.CreateClient();
        var program = StudentTestSupport.IdentityProgram();
        var definition = StudentTestSupport.Level("Echo", "7", "7");
        definition.Tests.Add(new() { Name = "hidden", Input = "8", ExpectedOutput = "9", Hidden = true });
        var response = await client.PostAsJsonAsync("/evaluate", new EvaluationRequest(program, definition));
        response.EnsureSuccessStatusCode();

        var results = await response.Content.ReadFromJsonAsync<List<EvaluationResult>>();
        Assert.Collection(results!,
            first => { Assert.Equal(definition.Tests[0].Id, first.TestId); Assert.True(first.Passed); Assert.Equal("7", first.Actual); },
            second => { Assert.Equal(definition.Tests[1].Id, second.TestId); Assert.False(second.Passed); Assert.Equal("8", second.Actual); });
    }

    [Fact]
    public async Task Rejects_invalid_and_oversized_graphs()
    {
        using var client = _factory.CreateClient();
        var definition = StudentTestSupport.Level("Echo", "7", "7");
        var program = new BlockProgram();
        var invalid = await client.PostAsJsonAsync("/evaluate", new EvaluationRequest(program, definition));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);
        Assert.NotEmpty((await invalid.Content.ReadFromJsonAsync<EvaluationErrors>())!.Errors);

        program.Nodes.AddRange(Enumerable.Range(0, EvaluationLimits.MaxNodes + 1).Select(_ => new BlockNode()));
        var oversized = await client.PostAsJsonAsync("/evaluate", new EvaluationRequest(program, definition));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, oversized.StatusCode);
    }
}
