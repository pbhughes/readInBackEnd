using Azure.Storage.Blobs;
using System.Security.Claims;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using ReadInTracker.API.Auth;
using ReadInTracker.API.Data;
using ReadInTracker.API.Services;

var builder = WebApplication.CreateBuilder(args);

var allowAnonymous = builder.Configuration.GetValue<bool>("Auth0:AllowAnonymous");
var auth0Domain = builder.Configuration["Auth0:Domain"];
var auth0Audience = builder.Configuration["Auth0:Audience"];
var swaggerClientId = builder.Configuration["Auth0:SwaggerClientId"] ?? builder.Configuration["Auth0:ClientId"];
var swaggerCallbackUrl = builder.Configuration["Auth0:SwaggerCallbackUrl"];
var hasAuth0Config =
    !string.IsNullOrWhiteSpace(auth0Domain) &&
    !string.IsNullOrWhiteSpace(auth0Audience) &&
    !auth0Domain.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) &&
    !auth0Audience.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);

if (!allowAnonymous)
{
    if (!hasAuth0Config)
    {
        throw new InvalidOperationException("Auth0 Domain and Audience must be configured when Auth0:AllowAnonymous is false.");
    }

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(opts =>
        {
            opts.Authority = $"https://{auth0Domain}/";
            opts.Audience = auth0Audience;
            opts.TokenValidationParameters = new TokenValidationParameters
            {
                NameClaimType = ClaimTypes.NameIdentifier,
                RoleClaimType = "https://readintracker/roles",
                ValidateIssuer = true
            };
            opts.Events = new JwtBearerEvents
            {
                OnChallenge = ctx =>
                {
                    ctx.HandleResponse();
                    ctx.Response.StatusCode = 401;
                    ctx.Response.ContentType = "application/json";
                    return ctx.Response.WriteAsync("{\"error\":\"Unauthorized\"}");
                },
                OnForbidden = ctx =>
                {
                    ctx.Response.StatusCode = 403;
                    ctx.Response.ContentType = "application/json";
                    return ctx.Response.WriteAsync("{\"error\":\"Insufficient permissions\"}");
                }
            };
        });
}
else
{
    builder.Services.AddAuthentication("NoOp")
        .AddScheme<AuthenticationSchemeOptions, NoOpAuthenticationHandler>("NoOp", opts => { });
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IAuthorizationHandler, ApiKeyAuthorizationHandler>();

builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("ApiKey", policy =>
        policy.AddRequirements(new ApiKeyRequirement()));

    if (allowAnonymous)
    {
        opts.DefaultPolicy = new AuthorizationPolicyBuilder()
            .RequireAssertion(_ => true)
            .Build();

        opts.AddPolicy("ReadData", policy =>
            policy.RequireAssertion(_ => true));

        opts.AddPolicy("WriteData", policy =>
            policy.RequireAssertion(_ => true));
    }
    else
    {
        opts.DefaultPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();

        opts.AddPolicy("ReadData", policy =>
            policy.RequireAuthenticatedUser().RequireClaim("permissions", "read:data"));

        opts.AddPolicy("WriteData", policy =>
            policy.RequireAuthenticatedUser().RequireClaim("permissions", "write:data"));
    }
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Auth0", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.OAuth2,
        Description = "Sign in with Auth0",
        Flows = new OpenApiOAuthFlows
        {
            AuthorizationCode = new OpenApiOAuthFlow
            {
                AuthorizationUrl = new Uri($"https://{auth0Domain}/authorize"),
                TokenUrl = new Uri($"https://{auth0Domain}/oauth/token"),
                Scopes = new Dictionary<string, string>
                {
                    ["openid"] = "OpenID scope",
                    ["profile"] = "Profile scope",
                    ["email"] = "Email scope",
                    ["read:data"] = "Read access",
                    ["write:data"] = "Write access"
                }
            }
        }
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {{
        new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference
            {
                Type = ReferenceType.SecurityScheme,
                Id = "Auth0"
            }
        },
        new[] { "openid", "profile", "email", "read:data", "write:data" }
    }});
});

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("Default")
        ?? "Server=localhost,1433;Database=ReadInTracker;User=sa;Password=Dagger26@;Encrypt=false;TrustServerCertificate=true;"));

builder.Services.AddHttpClient();
builder.Services.AddSingleton(
    new BlobServiceClient(builder.Configuration.GetConnectionString("AzureStorage")));

builder.Services.AddScoped<IFileStorageService, FileStorageService>();
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddScoped<IPersonnelService, PersonnelService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IReadInService, ReadInService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IInvitationService, InvitationService>();

builder.Services.AddCors(opt =>
    opt.AddPolicy("FrontendPolicy", policy =>
        policy.WithOrigins(
                builder.Configuration["AllowedOrigins"]?.Split(',')
                ?? ["http://localhost:5500"])
              .AllowAnyHeader()
              .AllowAnyMethod()));

// Configure OpenTelemetry logging for Aspire Dashboard
builder.Logging.AddOpenTelemetry(logging =>
{
    var resourceBuilder = ResourceBuilder.CreateDefault()
        .AddService("ReadInTracker.API", serviceVersion: "1.0.0");

    logging.SetResourceBuilder(resourceBuilder);
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    db.Database.ExecuteSqlRaw(@"
        IF NOT EXISTS (SELECT 1 FROM sysobjects WHERE name = 'ChatMessages' AND xtype = 'U')
        BEGIN
            CREATE TABLE ChatMessages (
                Id          INT            IDENTITY(1,1) PRIMARY KEY,
                ProjectId   INT            NOT NULL,
                PersonnelId INT            NOT NULL,
                Message     NVARCHAR(MAX)  NOT NULL,
                SentAt      DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
                CONSTRAINT FK_ChatMessages_Projects
                    FOREIGN KEY (ProjectId)   REFERENCES Projects(Id)   ON DELETE CASCADE,
                CONSTRAINT FK_ChatMessages_Personnel
                    FOREIGN KEY (PersonnelId) REFERENCES Personnel(Id)
            );
            CREATE INDEX IX_ChatMessages_ProjectId ON ChatMessages (ProjectId);
        END;
        
        IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Personnel' AND COLUMN_NAME = 'user_id')
        BEGIN
            ALTER TABLE Personnel ADD user_id NVARCHAR(450);
        END;
        
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Personnel_Email_UserId' AND object_id = OBJECT_ID('Personnel'))
        BEGIN
            CREATE UNIQUE INDEX IX_Personnel_Email_UserId ON Personnel(EmailAddress, user_id);
        END
    ");
}

app.UseSwagger(c =>
{
    c.RouteTemplate = "api/swagger/{documentName}/swagger.json";
});
app.UseSwaggerUI(c =>
{
    c.RoutePrefix = "api/swagger";
    c.SwaggerEndpoint("/api/swagger/v1/swagger.json", "Online Business SKIF API v1");

    if (hasAuth0Config)
    {
        c.OAuthClientId(swaggerClientId);
        c.OAuthAppName("Online Business SKIF Swagger UI");
        c.OAuthUsePkce();
        c.OAuthScopes("openid", "profile", "email", "read:data", "write:data");
        c.OAuthAdditionalQueryStringParams(new Dictionary<string, string>
        {
            ["audience"] = auth0Audience!
        });

        // Pin the redirect URI so Swagger always sends the same redirect_uri to Auth0,
        // regardless of how the browser URL was formed. Register THIS exact URL in Auth0
        // as an Allowed Callback URL for the SwaggerClientId SPA application.
        if (!string.IsNullOrWhiteSpace(swaggerCallbackUrl))
        {
            c.ConfigObject.AdditionalItems["oauth2RedirectUrl"] = swaggerCallbackUrl;
        }
    }
});

app.MapGet("/", () => Results.Redirect("/api/swagger")).AllowAnonymous();
app.MapGet("/swagger", () => Results.Redirect("/api/swagger")).AllowAnonymous();

if (hasAuth0Config)
{
    var callbackUrl = swaggerCallbackUrl ?? "{base-url}/api/swagger/oauth2-redirect.html";
    var origin = swaggerCallbackUrl != null
        ? new Uri(swaggerCallbackUrl).GetLeftPart(UriPartial.Authority)
        : "{base-url}";
    Console.WriteLine("=== Auth0 Swagger OAuth2 Configuration ===");
    Console.WriteLine($"  Register as SPA in Auth0 dashboard (Application type: Single Page Application)");
    Console.WriteLine($"  Allowed Callback URL : {callbackUrl}");
    Console.WriteLine($"  Allowed Web Origin   : {origin}");
    Console.WriteLine($"  Allowed Logout URL   : {origin}");
    Console.WriteLine("==========================================");
}

app.UseCors("FrontendPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
