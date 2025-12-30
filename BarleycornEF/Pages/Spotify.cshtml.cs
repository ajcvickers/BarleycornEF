using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using Barleycorn.Data;
using Barleycorn.Spotify;
using Microsoft.EntityFrameworkCore;

namespace Barleycorn.Pages;

// Keep antiforgery on form posts, but allow Spotify OAuth callback to bypass via IgnoreAntiforgeryToken
[ValidateAntiForgeryToken]
public class SpotifyModel(ISpotify spotify, ISpotifyImporter importer, IDbContextFactory<DbBarleycorn> dbFactory)
    : PageModel
{
    public bool IsSpotifyAuthenticated { get; private set; }
    public string? SpotifyId { get; private set; }
    public string? SpotifyName { get; private set; }
    public string? SpotifyEmail { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        // Populate UI state from the Spotify cookie auth, not the global principal.
        var authResult = await HttpContext.AuthenticateAsync("SpotifyCookie");
        if (authResult.Succeeded && authResult.Principal is { } principal)
        {
            IsSpotifyAuthenticated = true;
            SpotifyId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            SpotifyName = principal.FindFirstValue(ClaimTypes.Name) ?? principal.Identity?.Name;
            SpotifyEmail = principal.FindFirstValue(ClaimTypes.Email);

            // Try to read our application user id from claims
            if (Guid.TryParse(User.FindFirst("barleycorn_user_id")?.Value, out var userId))
            {
                await using var db = await dbFactory.CreateDbContextAsync();
                
                var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (user != null && user.SpotifyId != SpotifyId)
                {
                    user.SpotifyId = SpotifyId;
                    await db.SaveChangesAsync();
                }
            }
        }
        
        return Page();
    }

    // The OAuth redirect from Spotify is a GET to our callback path (/signin-spotify),
    // which then redirects the browser back to this page.
    public IActionResult OnGetLogin()
    {
        // Begin OAuth challenge with Spotify and return to this page after login
        var redirectUrl = Url.Page("/Spotify");
        return Challenge(new AuthenticationProperties { RedirectUri = redirectUrl }, "Spotify");
    }

    public async Task<IActionResult> OnPostLogout()
    {
        // Sign out only the Spotify cookie; do not affect the global app cookie
        await HttpContext.SignOutAsync("SpotifyCookie");
        return RedirectToPage("/Spotify");
    }

    // ---------------------------
    // Data hooks (Hybrid approach)
    // ---------------------------
    // These handlers are invoked via AJAX from the Spotify page when the left-side
    // selection changes. Implement your Spotify calls inside these methods and
    // return JSON shaped for your UI needs. Keep tokens on the server.

    // AJAX GET used by the page to load data; not a form post.
    public async Task<IActionResult> OnGetPlaylistsAsync(CancellationToken cancellationToken = default)
    {
        var accessToken = await FindAccessTokenAsync();
        if (accessToken is null)
        {
            return Unauthorized();
        }
        
        var playlists = await spotify.GetCurrentUserPlaylistsAsync(accessToken, cancellationToken);

        // Return playlists directly; System.Text.Json will camelCase properties for JS usage.
        return new JsonResult(new { type = "playlists", items = playlists });
    }

    public async Task<IActionResult> OnGetAlbumsAsync()
    {
        var accessToken = await FindAccessTokenAsync();
        if (accessToken is null)
        {
            return Unauthorized();
        }

        // var accessToken = await HttpContext.GetTokenAsync("SpotifyCookie", "access_token");
        // TODO: Fetch user albums (saved albums): GET https://api.spotify.com/v1/me/albums
        var placeholder = new
        {
            type = "albums",
            items = Array.Empty<object>(),
            note = "Implement Spotify fetch in OnGetAlbumsAsync()"
        };
        return new JsonResult(placeholder);
    }

    public async Task<IActionResult> OnGetLikedSongsAsync()
    {
        var accessToken = await FindAccessTokenAsync();
        if (accessToken is null)
        {
            return Unauthorized();
        }

        // var accessToken = await HttpContext.GetTokenAsync("SpotifyCookie", "access_token");
        // TODO: Fetch liked (saved) tracks: GET https://api.spotify.com/v1/me/tracks
        var placeholder = new
        {
            type = "liked-songs",
            items = Array.Empty<object>(),
            note = "Implement Spotify fetch in OnGetLikedSongsAsync()"
        };
        return new JsonResult(placeholder);
    }

    public async Task<IActionResult> OnPostImportPlaylist([FromForm] string? playlistId)
    {
        var accessToken = await FindAccessTokenAsync();
        if (accessToken is null
            || !Guid.TryParse(User.FindFirst("barleycorn_user_id")?.Value, out var userId))
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(playlistId))
        {
            return new JsonResult(new { success = false, message = "Missing playlist ID." });
        }

        await importer.ImportPlaylistAsync(accessToken, playlistId, userId);

        return new JsonResult(new { success = true });
    }

    private async Task<string?> FindAccessTokenAsync()
    {
        var authResult = await HttpContext.AuthenticateAsync("SpotifyCookie");
        if (!authResult.Succeeded || authResult.Principal is null)
        {
            return null;
        }

        var accessToken = await HttpContext.GetTokenAsync("SpotifyCookie", "access_token");
        return string.IsNullOrEmpty(accessToken)
            ? null
            : accessToken;
    }
}
