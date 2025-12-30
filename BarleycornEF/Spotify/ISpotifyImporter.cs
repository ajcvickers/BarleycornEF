using Barleycorn.Data;

namespace Barleycorn.Spotify;

public interface ISpotifyImporter
{
    Task<Playlist> ImportPlaylistAsync(string accessToken, string playlistId, Guid userId, CancellationToken cancellationToken = default);
}