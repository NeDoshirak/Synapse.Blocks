using Microsoft.AspNetCore.Mvc;
using Synapse.Blocks.Api.Auth;
using Synapse.Blocks.Api.Contracts.FactoryLevels;
using Synapse.Blocks.Api.FactoryLevels;

namespace Synapse.Blocks.Api.Endpoints;

public static class TeacherFactoryLevelEndpoints
{
    public static IEndpointRouteBuilder MapTeacherFactoryLevelEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/teacher/factory-levels")
            .RequireAuthorization("ActiveMfa")
            .AddEndpointFilter<AntiforgeryEndpointFilter>();
        group.MapGet("/", async (ICurrentUser current, FactoryLevelService levels, CancellationToken ct) =>
            Results.Ok(await levels.ListAsync(current.UserId, ct)));
        group.MapPost("/", async (CreateFactoryLevelRequest request, ICurrentUser current, FactoryLevelService levels, CancellationToken ct) =>
        {
            try
            {
                var created = await levels.CreateAsync(current.UserId, request.Definition, ct);
                return Results.Created($"/api/teacher/factory-levels/{created.Id}", created);
            }
            catch (FactoryLevelDefinitionValidationException ex)
            {
                return Results.UnprocessableEntity(new { errors = ex.Errors });
            }
        }).WithMetadata(new RequestSizeLimitAttribute(FactoryLevelDefinitionValidator.MaxSerializedBytes));
        group.MapGet("/{levelId:guid}", async (Guid levelId, ICurrentUser current, FactoryLevelService levels, CancellationToken ct) =>
        {
            var level = await levels.GetAsync(current.UserId, levelId, ct);
            return level is null ? Results.NotFound() : Results.Ok(level);
        });
        group.MapPut("/{levelId:guid}", async (Guid levelId, UpdateFactoryLevelRequest request, ICurrentUser current, FactoryLevelService levels, CancellationToken ct) =>
        {
            try
            {
                var updated = await levels.UpdateAsync(current.UserId, levelId, request.ExpectedVersionId, request.Definition, ct);
                return updated is null ? Results.NotFound() : Results.Ok(updated);
            }
            catch (FactoryLevelVersionConflictException)
            {
                return Results.Conflict(new { error = "The factory level changed. Reload it before saving." });
            }
            catch (FactoryLevelDefinitionValidationException ex)
            {
                return Results.UnprocessableEntity(new { errors = ex.Errors });
            }
        }).WithMetadata(new RequestSizeLimitAttribute(FactoryLevelDefinitionValidator.MaxSerializedBytes));
        group.MapGet("/{levelId:guid}/versions", async (Guid levelId, ICurrentUser current, FactoryLevelService levels, CancellationToken ct) =>
        {
            var versions = await levels.GetVersionsAsync(current.UserId, levelId, ct);
            return versions is null ? Results.NotFound() : Results.Ok(versions);
        });
        return app;
    }
}
