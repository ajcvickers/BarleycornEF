using System.Security.Claims;
using System.Text.Json;
using AspNet.Security.OAuth.GitHub;
using Barleycorn.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.EntityFrameworkCore;

namespace Barleycorn;

public static class WebApplicationBuilderExtensions
{
    public static void ConfigureSpotifyAuth(this WebApplicationBuilder appBuilder, OAuthOptions oAuthOptions)
    {
        oAuthOptions.ClientId = appBuilder.Configuration["Authentication:Spotify:ClientId"] ?? string.Empty;
        oAuthOptions.ClientSecret = appBuilder.Configuration["Authentication:Spotify:ClientSecret"] ?? string.Empty;
        oAuthOptions.CallbackPath = "/signin-spotify";

        oAuthOptions.AuthorizationEndpoint = "https://accounts.spotify.com/authorize";
        oAuthOptions.TokenEndpoint = "https://accounts.spotify.com/api/token";
        oAuthOptions.UserInformationEndpoint = "https://api.spotify.com/v1/me";

        oAuthOptions.Scope.Add("user-read-email");
        oAuthOptions.Scope.Add("playlist-read-collaborative");
        oAuthOptions.Scope.Add("playlist-read-private");

        oAuthOptions.SaveTokens = true;
        oAuthOptions.SignInScheme = "SpotifyCookie";

        oAuthOptions.ClaimActions.MapJsonKey(ClaimTypes.NameIdentifier, "id");
        oAuthOptions.ClaimActions.MapJsonKey(ClaimTypes.Name, "display_name");
        oAuthOptions.ClaimActions.MapJsonKey(ClaimTypes.Email, "email");

        oAuthOptions.Events = new OAuthEvents
        {
            OnCreatingTicket = async context =>
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, context.Options.UserInformationEndpoint);
                request.Headers.Accept.Add(
                    new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
                request.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", context.AccessToken);

                using var response = await context.Backchannel.SendAsync(request,
                    HttpCompletionOption.ResponseHeadersRead, context.HttpContext.RequestAborted);
                response.EnsureSuccessStatusCode();

                using var user = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                context.RunClaimActions(user.RootElement);
            }
        };
    }

    public static void ConfigureGoogleAuth(this WebApplicationBuilder appBuilder, GoogleOptions googleOptions)
    {
        googleOptions.ClientId = appBuilder.Configuration["Authentication:Google:ClientId"] ?? string.Empty;
        googleOptions.ClientSecret = appBuilder.Configuration["Authentication:Google:ClientSecret"] ?? string.Empty;
        googleOptions.Events = new OAuthEvents
        {
            OnCreatingTicket = context =>
            {
                context.Identity?.AddClaim(new Claim("auth_provider", "Google"));
                return Task.CompletedTask;
            }
        };
    }

    public static void ConfigureGitHubAuth(this WebApplicationBuilder appBuilder,
        GitHubAuthenticationOptions gitHubAuthenticationOptions)
    {
        gitHubAuthenticationOptions.ClientId =
            appBuilder.Configuration["Authentication:GitHub:ClientId"] ?? string.Empty;
        gitHubAuthenticationOptions.ClientSecret =
            appBuilder.Configuration["Authentication:GitHub:ClientSecret"] ?? string.Empty;
        gitHubAuthenticationOptions.Scope.Add("user:email");
        // Optionally map common claims (handler maps several by default)
        gitHubAuthenticationOptions.ClaimActions.MapJsonKey(ClaimTypes.Name, "name");
        gitHubAuthenticationOptions.ClaimActions.MapJsonKey(ClaimTypes.Email, "email");
        gitHubAuthenticationOptions.Events = new OAuthEvents
        {
            OnCreatingTicket = context =>
            {
                context.Identity?.AddClaim(new Claim("auth_provider", "GitHub"));
                return Task.CompletedTask;
            }
        };
    }

    public static void ConfigureMicrosoftAuth(this WebApplicationBuilder appBuilder,
        MicrosoftAccountOptions microsoftAccountOptions)
    {
        microsoftAccountOptions.ClientId =
            appBuilder.Configuration["Authentication:Microsoft:ClientId"] ?? string.Empty;
        microsoftAccountOptions.ClientSecret =
            appBuilder.Configuration["Authentication:Microsoft:ClientSecret"] ?? string.Empty;
        microsoftAccountOptions.Scope.Add("openid");
        microsoftAccountOptions.Scope.Add("profile");
        microsoftAccountOptions.Scope.Add("email");
        microsoftAccountOptions.AuthorizationEndpoint =
            "https://login.microsoftonline.com/consumers/oauth2/v2.0/authorize";
        microsoftAccountOptions.TokenEndpoint = "https://login.microsoftonline.com/consumers/oauth2/v2.0/token";
        microsoftAccountOptions.UserInformationEndpoint = "https://graph.microsoft.com/oidc/userinfo";
        microsoftAccountOptions.ClaimActions.MapJsonKey(ClaimTypes.Name, "name");
        microsoftAccountOptions.ClaimActions.MapJsonKey(ClaimTypes.Email, "email");
        microsoftAccountOptions.SaveTokens = true;
        microsoftAccountOptions.Events = new OAuthEvents
        {
            OnCreatingTicket = context =>
            {
                context.Identity?.AddClaim(new Claim("auth_provider", "Microsoft"));
                return Task.CompletedTask;
            }
        };
    }

    public static void ConfigureCookies(this WebApplicationBuilder appBuilder,
        CookieAuthenticationOptions cookieAuthenticationOptions)
    {
        cookieAuthenticationOptions.LoginPath = "/";

        cookieAuthenticationOptions.Events = new CookieAuthenticationEvents
        {
            OnSigningIn = async context =>
            {
                if (context.Principal?.Identity is ClaimsIdentity id)
                {
                    // Ensure we always have a displayable name
                    var email = id.FindFirst(ClaimTypes.Email)?.Value;
                    var name = id.FindFirst(ClaimTypes.Name)?.Value;
                    var nameId = id.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                 ?? id.FindFirst("sub")?.Value
                                 ?? id.FindFirst("id")?.Value;

                    name ??= nameId ?? email;
                    nameId ??= name ?? email;

                    if (string.IsNullOrEmpty(nameId)
                        || string.IsNullOrEmpty(name))
                    {
                        throw new InvalidOperationException("The auth provider did not provide a usable identifier.");
                    }

                    var existingId = id.FindFirst(ClaimTypes.Name)?.Value;
                    if (string.IsNullOrEmpty(existingId))
                    {
                        id.AddClaim(new Claim(ClaimTypes.Name, nameId));
                    }

                    var services = context.HttpContext.RequestServices;
                    
                    var provider = id.FindFirst("auth_provider")?.Value;
                    if (string.IsNullOrWhiteSpace(provider))
                    {
                        throw new InvalidOperationException("The auth provider could not nbe found.");
                    }

                    await using var db = await services
                        .GetRequiredService<IDbContextFactory<DbBarleycorn>>()
                        .CreateDbContextAsync();

                    var user = provider switch
                    {
                        "Google" => await db.Users.FirstOrDefaultAsync(u => u.GoogleId == nameId),
                        "GitHub" => await db.Users.FirstOrDefaultAsync(u => u.GithubId == nameId),
                        "Microsoft" => await db.Users.FirstOrDefaultAsync(u => u.MicrosoftId == nameId),
                        _ => null
                    };

                    if (user is null)
                    {
                        user = new User(name, email ?? "<unknown>");

                        switch (provider)
                        {
                            case "Microsoft":
                                user.MicrosoftId = nameId;
                                break;
                            case "GitHub":
                                user.GithubId = nameId;
                                break;
                            default:
                                user.GoogleId = nameId;
                                break;
                        }
                        
                        db.Add(user);
                        await db.SaveChangesAsync();
                    }

                    var existing = id.FindFirst("barleycorn_user_id");
                    if (existing is not null)
                    {
                        id.RemoveClaim(existing);
                    }
                    id.AddClaim(new Claim("barleycorn_user_id", user.Id.ToString()));
                }
            }
        };
    }
}