namespace ReadInTracker.API.Auth;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;

/// <summary>
/// Attribute to mark endpoints that require API key authentication
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RequireApiKeyAttribute : Attribute
{
}

/// <summary>
/// Authorization handler for API key validation
/// </summary>
public class ApiKeyAuthorizationHandler : AuthorizationHandler<ApiKeyRequirement>
{
    private readonly IConfiguration _configuration;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ApiKeyAuthorizationHandler(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
    {
        _configuration = configuration;
        _httpContextAccessor = httpContextAccessor;
    }

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ApiKeyRequirement requirement)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null)
        {
            context.Fail();
            return Task.CompletedTask;
        }

        // Check if the endpoint requires API key
        var endpoint = httpContext.GetEndpoint();
        if (endpoint?.Metadata.GetOrderedMetadata<RequireApiKeyAttribute>().Any() != true)
        {
            // Not an API key protected endpoint
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // Extract API key from header or query string
        string? apiKey = null;
        if (httpContext.Request.Headers.TryGetValue("X-API-Key", out var headerValue))
        {
            apiKey = headerValue.FirstOrDefault();
        }

        // If not in header, check query string
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            apiKey = httpContext.Request.Query["api_key"].FirstOrDefault();
        }

        // Validate API key
        var validApiKey = _configuration["ApiKey:Secret"];
        if (!string.IsNullOrWhiteSpace(apiKey) && apiKey == validApiKey)
        {
            context.Succeed(requirement);
        }
        else
        {
            context.Fail();
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// API Key Authorization Requirement
/// </summary>
public class ApiKeyRequirement : IAuthorizationRequirement
{
}

/// <summary>
/// No-operation authentication handler used as a fallback default scheme
/// </summary>
public class NoOpAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public NoOpAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // This handler doesn't authenticate anything, it's just a no-op default
        return Task.FromResult(AuthenticateResult.NoResult());
    }
}

/// <summary>
/// Authentication scheme configuration for API Key
/// </summary>
public class ApiKeyAuthenticationScheme : AuthenticationSchemeOptions
{
}
