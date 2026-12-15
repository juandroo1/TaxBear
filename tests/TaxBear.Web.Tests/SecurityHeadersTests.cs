using System.Net;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Mvc.Testing;

using TaxBear.Web.Security;

namespace TaxBear.Web.Tests;

/// <summary>Security-Header und Content-Security-Policy (plan.md, Abschnitt 6; AK-7.2, AK-8.1).</summary>
public sealed partial class SecurityHeadersTests(ProductionAppFactory factory) : IClassFixture<ProductionAppFactory>
{
    private const string Csp = "Content-Security-Policy";

    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/fragebogen", HttpStatusCode.OK)]
    [InlineData("/gibt-es-nicht", HttpStatusCode.NotFound)]
    public async Task Every_inline_script_carries_the_nonce_from_the_csp_header(string path, HttpStatusCode expected)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
        var nonce = NonceOf(SingleHeader(response, Csp));
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var inlineScripts = ScriptTag().Matches(html)
            .Select(match => WebUtility.HtmlDecode(match.Value))
            .Where(tag => !tag.Contains(" src=", StringComparison.Ordinal))
            .ToArray();
        Assert.Contains(inlineScripts, tag => tag.Contains("type=\"importmap\"", StringComparison.Ordinal));
        Assert.All(inlineScripts, tag => Assert.Contains($"nonce=\"{nonce}\"", tag, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Csp_allows_only_the_own_origin_webassembly_and_the_nonce()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        var policy = SingleHeader(response, Csp);
        var nonce = NonceOf(policy);
        var expected = new Dictionary<string, string[]>
        {
            ["default-src"] = ["'self'"],
            ["script-src"] = ["'self'", "'wasm-unsafe-eval'", $"'nonce-{nonce}'"],
            ["style-src"] = ["'self'"],
            ["img-src"] = ["'self'", "data:"],
            ["connect-src"] = ["'self'"],
            ["base-uri"] = ["'self'"],
            ["form-action"] = ["'self'"],
            ["object-src"] = ["'none'"],
            ["frame-ancestors"] = ["'none'"],
        };
        Assert.Equal(expected, Directives(policy));
        var sources = Directives(policy).Values.SelectMany(values => values).ToArray();
        Assert.DoesNotContain("'unsafe-inline'", sources);
        Assert.DoesNotContain("'unsafe-eval'", sources);
    }

    [Fact]
    public async Task Nonce_is_random_and_new_for_every_request()
    {
        using var client = factory.CreateClient();

        using var first = await client.GetAsync("/", TestContext.Current.CancellationToken);
        using var second = await client.GetAsync("/", TestContext.Current.CancellationToken);

        var nonce = NonceOf(SingleHeader(first, Csp));
        Assert.NotEqual(nonce, NonceOf(SingleHeader(second, Csp)));
        Assert.Equal(16, Convert.FromHexString(nonce).Length);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/health")]
    [InlineData("/gibt-es-nicht")]
    public async Task Every_response_carries_the_security_headers(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Contains("frame-ancestors 'none'", SingleHeader(response, Csp), StringComparison.Ordinal);
        Assert.Equal("nosniff", SingleHeader(response, "X-Content-Type-Options"));
        Assert.Equal("DENY", SingleHeader(response, "X-Frame-Options"));
        Assert.Equal("no-referrer", SingleHeader(response, "Referrer-Policy"));
        Assert.Equal(SecurityHeadersMiddleware.PermissionsPolicy, SingleHeader(response, "Permissions-Policy"));
    }

    /// <summary>Ein Jahr, ohne Subdomains und ohne Preload (Entscheidungsprotokoll vom 2026-12-15, Task 6.1).</summary>
    [Fact]
    public async Task Hsts_is_sent_over_https_for_a_year()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://taxbear.test") });

        using var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.Equal("max-age=31536000", SingleHeader(response, "Strict-Transport-Security"));
    }

    [Fact]
    public async Task Hsts_is_not_sent_over_http()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("http://taxbear.test") });

        using var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.False(response.Headers.Contains("Strict-Transport-Security"));
    }

    internal static string SingleHeader(HttpResponseMessage response, string name)
    {
        Assert.True(response.Headers.TryGetValues(name, out var values), $"Header {name} fehlt.");
        return Assert.Single(values);
    }

    internal static string NonceOf(string policy)
    {
        var match = NonceSource().Match(policy);
        Assert.True(match.Success, $"Keine Nonce in der CSP: {policy}");
        return match.Groups[1].Value;
    }

    private static Dictionary<string, string[]> Directives(string policy) =>
        policy.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(directive => directive.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToDictionary(parts => parts[0], parts => parts[1..]);

    [GeneratedRegex("<script\\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex ScriptTag();

    [GeneratedRegex("'nonce-([A-Za-z0-9+/_=-]+)'")]
    private static partial Regex NonceSource();
}

/// <summary>In Development meldet die CSP Verstösse nur, damit der Browser-Refresh von dotnet watch funktioniert.</summary>
public sealed class SecurityHeadersDevelopmentTests(DevelopmentAppFactory factory) : IClassFixture<DevelopmentAppFactory>
{
    [Fact]
    public async Task Development_reports_csp_violations_without_blocking()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.False(response.Headers.Contains("Content-Security-Policy"));
        var policy = SecurityHeadersTests.SingleHeader(response, "Content-Security-Policy-Report-Only");
        Assert.Contains("'wasm-unsafe-eval'", policy, StringComparison.Ordinal);
        SecurityHeadersTests.NonceOf(policy);
    }

    [Fact]
    public async Task Development_sends_no_hsts()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://taxbear.test") });

        using var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.False(response.Headers.Contains("Strict-Transport-Security"));
    }
}
