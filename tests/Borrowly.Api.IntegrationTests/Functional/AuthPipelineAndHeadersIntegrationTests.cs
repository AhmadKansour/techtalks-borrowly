using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Borrowly.Api.IntegrationTests.Fixtures;
using Microsoft.IdentityModel.Tokens;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class AuthPipelineAndHeadersIntegrationTests
{
    private readonly BorrowlyWebApplicationFactory _factory;

    public AuthPipelineAndHeadersIntegrationTests(BorrowlyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static string UniquePhone() =>
        $"96181{Random.Shared.Next(100_000, 999_999)}";

    [Fact]
    public async Task G01_G02_SecurityHeadersMiddleware_SetsHardenedHeadersAndNoStoreOnAuth()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/auth/providers");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("nosniff", resp.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", resp.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", resp.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("no-store", resp.Headers.CacheControl?.ToString() ?? string.Empty);
    }

    [Fact]
    public async Task G05_G06_G07_G08_JwtPipeline_RejectsMissingInvalidTamperedAndExpiredTokens()
    {
        var client = _factory.CreateClient();

        // Missing token
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/profile")).StatusCode);

        // Malformed token
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not.a.jwt");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/profile")).StatusCode);

        // Validly formatted JWT signed with wrong key
        var wrongKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("WrongSigningKeyThatMustFailValidation123!"));
        var forged = new JwtSecurityToken(
            issuer: "Borrowly.IntegrationTests",
            audience: "Borrowly.IntegrationTests.Client",
            claims: [new Claim(ClaimTypes.NameIdentifier, "1"), new Claim("security_stamp", "abc")],
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(wrongKey, SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", new JwtSecurityTokenHandler().WriteToken(forged));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/profile")).StatusCode);

        // Expired token signed with real key
        var realKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("IntegrationTestSigningKeyAtLeast32BytesLong!"));
        var expired = new JwtSecurityToken(
            issuer: "Borrowly.IntegrationTests",
            audience: "Borrowly.IntegrationTests.Client",
            claims: [new Claim(ClaimTypes.NameIdentifier, "1"), new Claim("security_stamp", "abc")],
            notBefore: DateTime.UtcNow.AddMinutes(-20),
            expires: DateTime.UtcNow.AddMinutes(-5),
            signingCredentials: new SigningCredentials(realKey, SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", new JwtSecurityTokenHandler().WriteToken(expired));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/profile")).StatusCode);
    }

    [Fact]
    public async Task G09_JwtPipeline_RejectsValidlySignedTokenWithStaleSecurityStamp()
    {
        var client = _factory.CreateClient();
        var auth = await _factory.RegisterVerifyAndLoginAsync(
            client, "G09 Stamp", $"g09-{Guid.NewGuid():N}@university.edu", UniquePhone());

        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, auth.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await authed.GetAsync("/api/profile")).StatusCode);

        // Rotate stamp via logout-all
        await authed.PostAsync("/api/auth/logout-all", null);

        // Same JWT still within 15-min exp must now fail OnTokenValidated
        Assert.Equal(HttpStatusCode.Unauthorized, (await authed.GetAsync("/api/profile")).StatusCode);
    }

    [Fact]
    public async Task G10_CorsPolicy_AllowsConfiguredOriginAndBlocksUntrustedOrigin()
    {
        var client = _factory.CreateClient();

        var allowedReq = new HttpRequestMessage(HttpMethod.Get, "/api/auth/providers");
        allowedReq.Headers.Add("Origin", "http://localhost:5173");
        var allowedResp = await client.SendAsync(allowedReq);
        Assert.True(allowedResp.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowedValues));
        Assert.Contains("http://localhost:5173", allowedValues);

        var blockedReq = new HttpRequestMessage(HttpMethod.Get, "/api/auth/providers");
        blockedReq.Headers.Add("Origin", "https://evil-attacker.example");
        var blockedResp = await client.SendAsync(blockedReq);
        Assert.False(blockedResp.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
