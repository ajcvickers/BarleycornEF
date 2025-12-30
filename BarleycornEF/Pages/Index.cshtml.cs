using Barleycorn.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Barleycorn.Pages;

public class IndexModel(IDbContextFactory<DbBarleycorn> dbFactory) : PageModel
{
    public string? TopCardMessage { get; private set; }
    public string? InitialSelection { get; private set; }
    public Guid? InitialId { get; private set; }

    public async Task OnGetAsync(string? selection = null, Guid? id = null)
    {
        InitialSelection = selection;
        InitialId = id;

        if (!IsAuthenticated())
        {
            return;
        }

        if (TryGetUserId(out var userId))
        {
            await using var db = await dbFactory.CreateDbContextAsync();

            var userInfo = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new
                {
                    u.DisplayName,
                    PlaylistCount = u.SavedPlaylists.Count,
                    ReleaseCount = u.SavedReleases.Count,
                    ArtistCount = u.SavedArtists.Count
                })
                .FirstOrDefaultAsync();

            var displayName = userInfo?.DisplayName ?? User?.Identity?.Name;
            if (!string.IsNullOrWhiteSpace(displayName))
            {
                var playlists = userInfo?.PlaylistCount ?? 0;
                var releases = userInfo?.ReleaseCount ?? 0;
                var artists = userInfo?.ArtistCount ?? 0;

                var playlistsNoun = playlists == 1 ? "playlist" : "playlists";
                var releasesNoun = releases == 1 ? "release" : "releases";
                var artistsNoun = artists == 1 ? "artist" : "artists";

                TopCardMessage =
                    $"Explore {displayName}'s music, with {playlists} {playlistsNoun}, {releases} {releasesNoun}, and {artists} {artistsNoun} to choose from!";
            }
        }
    }

    public async Task<IActionResult> OnGetPlaylistsAsync()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        await using var db = await dbFactory.CreateDbContextAsync();

        var user = await FindUserAsync(db, userId);
        if (user == null)
        {
            return NotFound();
        }

        var playlists = await db.Playlists
            .AsNoTracking()
            .Where(p => p.SavedBy.Contains(user))
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Description,
                p.SpotifyId,
                p.SpotifyUri,
                p.Public,
                p.Collaborative,
                OwnerName = p.Owner != null ? p.Owner.DisplayName : null,
                TrackCount = p.Tracks.Count,
                Tracks = p.Tracks.Select(pt => new
                {
                    pt.Track.Id,
                    pt.Track.Name,
                    pt.Track.DurationMs,
                    Artists = pt.Track.Artists.Select(a => new { a.Id, a.Name }).ToList()
                }).ToList(),
                Images = p.Images.Select(i => i.ImageUri.ToString())
            })
            .ToListAsync();

        return new JsonResult(new { items = playlists });
    }

    public async Task<IActionResult> OnGetArtistsAsync()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        await using var db = await dbFactory.CreateDbContextAsync();
        
        var user = await FindUserAsync(db, userId);
        if (user == null)
        {
            return NotFound();
        }

        var artists = await db.Artists
            .AsNoTracking()
            .Where(p => p.SavedBy.Contains(user))
            .OrderBy(a => a.Name)
            .Select(a => new
            {
                a.Id,
                a.Name,
                a.SpotifyId,
                a.SpotifyUri,
                TrackCount = a.Tracks.Count,
                a.FollowerCount,
                a.Genres,
                Images = a.Images.Select(i => i.ImageUri.ToString()),
                Releases = a.Releases.Select(r => new { r.Id, r.Name }).OrderBy(r => r.Name).ToList()
            })
            .ToListAsync();

        return new JsonResult(new { items = artists });
    }

    public async Task<IActionResult> OnGetAllReleasesAsync() 
        => await GetReleasesAsync(null);

    public async Task<IActionResult> OnGetAlbumsAsync() 
        => await GetReleasesAsync(ReleaseType.Album);

    public async Task<IActionResult> OnGetCompilationsAsync() 
        => await GetReleasesAsync(ReleaseType.Compilation);

    public async Task<IActionResult> OnGetSinglesAsync() 
        => await GetReleasesAsync(ReleaseType.Single);

    private async Task<IActionResult> GetReleasesAsync(ReleaseType? type)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        await using var db = await dbFactory.CreateDbContextAsync();

        var user = await FindUserAsync(db, userId);
        if (user == null)
        {
            return NotFound();
        }

        var query = db.Releases
            .AsNoTracking()
            .Where(p => p.SavedBy.Contains(user));

        if (type.HasValue)
        {
            query = query.Where(r => r.Type == type.Value);
        }

        var releases = await query
            .OrderBy(r => r.Name)
            .Select(r => new
            {
                r.Id,
                r.Name,
                ReleaseYear = r.ReleaseDate.Year,
                r.Label,
                Type = r.Type.ToString(),
                r.Popularity,
                r.Isrc,
                r.Ean,
                r.Upc,
                r.SpotifyUri,
                Artists = r.Artists.Select(a => new { a.Id, a.Name }),
                Copyrights = r.Copyrights.Select(c => new { c.Text, c.Type }),
                Images = r.Images.Select(i => i.ImageUri.ToString()),
                Tracks = r.Tracks.OrderBy(t => t.DiscNumber).ThenBy(t => t.TrackNumber).Select(t => new
                {
                    t.Name,
                    t.DurationMs,
                    t.DiscNumber,
                    t.TrackNumber,
                    t.Id
                })
            })
            .ToListAsync();

        return new JsonResult(new { items = releases });
    }

    public async Task<IActionResult> OnGetTracksAsync()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        await using var db = await dbFactory.CreateDbContextAsync();

        var user = await FindUserAsync(db, userId);
        if (user == null)
        {
            return NotFound();
        }

        var releases = await db.Releases
            .AsNoTracking()
            .Include(p => p.Tracks).ThenInclude(t => t.Artists)
            .Include(p => p.Images)
            .Where(p => p.SavedBy.Contains(user))
            .ToListAsync();

        var releaseTracks = releases.SelectMany(p => p.Tracks).ToList();
        var releasedIds = releaseTracks.Select(t => t.Id).ToList();

        var playlists = await db.Playlists
            .AsNoTracking()
            .Include(p => p.Tracks).ThenInclude(t => t.Track).ThenInclude(t => t.Artists)
            .Include(p => p.Tracks).ThenInclude(t => t.Track).ThenInclude(t => t.Release)
            .Where(p => p.SavedBy.Contains(user))
            .ToListAsync();

        var playlistTracks = playlists.SelectMany(p => p.Tracks)
            .Where(t => !releasedIds.Contains(t.Track.Id))
            .Select(t => t.Track)
            .ToList();

        var tracks = releaseTracks.Concat(playlistTracks)
            .OrderBy(t => t.Name)
            .Select(t => new
            {
                t.Id,
                t.Name,
                t.DurationMs,
                t.SpotifyId,
                t.SpotifyUri,
                t.Explicit,
                t.TrackNumber,
                t.DiscNumber,
                t.Isrc,
                t.Ean,
                t.Upc,
                Artists = t.Artists.Select(a => new { a.Id, a.Name }),
                ReleaseName = t.Release.Name,
                ReleaseId = t.Release.Id,
                Images = t.Release.Images.Select(i => i.ImageUri.ToString())
            })
            .ToList();

        return new JsonResult(new { items = tracks });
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

    private bool IsAuthenticated()
        => User?.Identity?.IsAuthenticated ?? false;

    private bool TryGetUserId(out Guid userId)
    {
        if (!IsAuthenticated())
        {
            userId = Guid.Empty;
            return false;
        }

        return Guid.TryParse(User.FindFirst("barleycorn_user_id")?.Value, out userId);
    }

    private async Task<User?> FindUserAsync(DbBarleycorn db, Guid userId) 
        => await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId);
}