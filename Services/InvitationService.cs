using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace ReadInTracker.API.Services;

public interface IInvitationService
{
    Task<bool> SendInvitationAsync(string email, string? name = null);
}

public class InvitationService(IConfiguration config, IHttpClientFactory httpClientFactory) : IInvitationService
{
    private readonly string _domain = config["Auth0:Domain"] ?? "";
    private readonly string _clientId = config["Auth0:ManagementApiClientId"] ?? "";
    private readonly string _clientSecret = config["Auth0:ManagementApiClientSecret"] ?? "";
    private readonly string _audience = config["Auth0:ManagementApiAudience"] ?? "";
    private readonly string _invitationCallbackUrl = config["Auth0:InvitationCallbackUrl"] ?? "";
    private string? _cachedAccessToken;
    private DateTime _tokenExpiration = DateTime.MinValue;

    public async Task<bool> SendInvitationAsync(string email, string? name = null)
    {
        if (string.IsNullOrWhiteSpace(_clientId) || string.IsNullOrWhiteSpace(_clientSecret))
            throw new InvalidOperationException("Auth0 Management API credentials not configured");

        var accessToken = await GetAccessTokenAsync();
        var client = httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        // Step 1: Create the user
        var userData = new
        {
            email = email,
            password = GenerateRandomPassword(), // Generate a temporary password
            name = name ?? email,
            connection = "Username-Password-Authentication",
            user_metadata = new { },
            app_metadata = new { }
        };

        var json = JsonSerializer.Serialize(userData);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            var createUserResponse = await client.PostAsync(
                $"https://{_domain}/api/v2/users",
                content);

            string userId = null;

            // If user already exists (409 Conflict), we'll continue to send reset email
            if (createUserResponse.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                // User exists, get their ID from the user list
                var usersResponse = await client.GetAsync(
                    $"https://{_domain}/api/v2/users?q=email:\"{email}\"&search_engine=v3");

                if (usersResponse.IsSuccessStatusCode)
                {
                    var usersJson = await usersResponse.Content.ReadAsStringAsync();
                    using var usersDoc = JsonDocument.Parse(usersJson);
                    if (usersDoc.RootElement.GetArrayLength() > 0)
                    {
                        userId = usersDoc.RootElement[0].GetProperty("user_id").GetString();
                    }
                }
            }
            else if (createUserResponse.IsSuccessStatusCode)
            {
                // New user created, extract the user ID
                var createJson = await createUserResponse.Content.ReadAsStringAsync();
                using var createDoc = JsonDocument.Parse(createJson);
                userId = createDoc.RootElement.GetProperty("user_id").GetString();
            }
            else
            {
                var errorContent = await createUserResponse.Content.ReadAsStringAsync();
                throw new InvalidOperationException($"Failed to create/find user: {errorContent}");
            }

            if (string.IsNullOrEmpty(userId))
                throw new InvalidOperationException("Could not determine user ID for sending invitation");

            // Step 2: Send password reset ticket (invitation link)
            var ticketData = new
            {
                result_url = _invitationCallbackUrl,
                user_id = userId,
                ttl_sec = 604800 // 7 days
            };

            var ticketJson = JsonSerializer.Serialize(ticketData);
            var ticketContent = new StringContent(ticketJson, Encoding.UTF8, "application/json");

            var ticketResponse = await client.PostAsync(
                $"https://{_domain}/api/v2/tickets/password-change",
                ticketContent);

            if (!ticketResponse.IsSuccessStatusCode)
            {
                var errorContent = await ticketResponse.Content.ReadAsStringAsync();
                throw new InvalidOperationException($"Failed to create password reset ticket: {errorContent}");
            }

            return true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to send invitation via Auth0: {ex.Message}", ex);
        }
    }

    private static string GenerateRandomPassword()
    {
        // Generate a strong temporary password
        const string validChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!@#$%";
        var random = new System.Random();
        var password = new StringBuilder();
        for (int i = 0; i < 16; i++)
        {
            password.Append(validChars[random.Next(validChars.Length)]);
        }
        return password.ToString();
    }

    private async Task<string> GetAccessTokenAsync()
    {
        // Return cached token if still valid
        if (!string.IsNullOrEmpty(_cachedAccessToken) && DateTime.UtcNow < _tokenExpiration)
            return _cachedAccessToken;

        var client = httpClientFactory.CreateClient();
        var tokenRequest = new
        {
            client_id = _clientId,
            client_secret = _clientSecret,
            audience = _audience,
            grant_type = "client_credentials"
        };

        var json = JsonSerializer.Serialize(tokenRequest);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            var response = await client.PostAsync(
                $"https://{_domain}/oauth/token",
                content);

            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException($"Failed to get Auth0 access token: {response.StatusCode}");

            var responseJson = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseJson);
            var root = doc.RootElement;

            var token = root.GetProperty("access_token").GetString();
            var expiresIn = root.GetProperty("expires_in").GetInt32();

            _cachedAccessToken = token;
            _tokenExpiration = DateTime.UtcNow.AddSeconds(expiresIn - 60); // Refresh 60 seconds before expiration

            return token ?? throw new InvalidOperationException("Missing access token in Auth0 response");
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to authenticate with Auth0: {ex.Message}", ex);
        }
    }
}
