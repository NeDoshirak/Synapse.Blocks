using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Synapse.Blocks.Api.Auth;
using Synapse.Blocks.Api.Contracts.Auth;

namespace Synapse.Blocks.Api.Tests.Infrastructure;

public static class TeacherTestClients
{
    public const string AdminEmail = "admin@example.test";
    public const string AdminPassword = "Admin-password-123!";
    public const string TeacherPassword = "Teacher-password-123!";

    public static async Task<HttpClient> CreateAsync(ApiWebApplicationFactory factory)
    {
        using var admin = await SignInAsync(factory, AdminEmail, AdminPassword);
        var email = $"teacher-{Guid.NewGuid():N}@example.test";
        var issued = await admin.PostAsJsonAsync("/api/platform/invitations", new { email });
        issued.EnsureSuccessStatusCode();
        var token = await ReadInvitationTokenAsync(issued);
        var accepted = await admin.PostAsJsonAsync("/api/platform/invitations/accept",
            new { token, password = TeacherPassword, firstName = "Test", lastName = "Teacher" });
        accepted.EnsureSuccessStatusCode();
        return await SignInAsync(factory, email, TeacherPassword);
    }

    public static async Task<string> ReadInvitationTokenAsync(HttpResponseMessage response)
    {
        var invitation = await response.Content.ReadFromJsonAsync<InvitationCreatedDto>();
        return QueryHelpers.ParseQuery(new Uri(invitation!.InvitationUrl).Query)["token"].Single()!;
    }

    public static async Task<HttpClient> SignInAsync(ApiWebApplicationFactory factory, string email, string password)
    {
        var client = factory.CreateClient(new() { HandleCookies = true });
        // Provision a real recovery factor for the disposable fixture account, then sign in over HTTP.
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = (await users.FindByEmailAsync(email))!;
        if (!user.TwoFactorEnabled)
        {
            Assert.True((await users.ResetAuthenticatorKeyAsync(user)).Succeeded);
            Assert.True((await users.SetTwoFactorEnabledAsync(user, true)).Succeeded);
        }
        var recoveryCode = Assert.Single((await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 1))!);

        await RefreshCsrfAsync(client);
        var login = await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password });
        login.EnsureSuccessStatusCode();
        Assert.Equal("twoFactor", (await login.Content.ReadFromJsonAsync<AuthStepDto>())!.NextStep);
        var verified = await client.PostAsJsonAsync("/api/auth/recovery-codes/sign-in", new { code = recoveryCode });
        verified.EnsureSuccessStatusCode();
        await RefreshCsrfAsync(client);
        return client;
    }

    private static async Task RefreshCsrfAsync(HttpClient client)
    {
        var csrf = await client.GetFromJsonAsync<CsrfDto>("/api/auth/csrf");
        client.DefaultRequestHeaders.Remove("RequestVerificationToken");
        client.DefaultRequestHeaders.Add("RequestVerificationToken", csrf!.RequestToken);
    }

    private sealed record CsrfDto(string RequestToken);
}
