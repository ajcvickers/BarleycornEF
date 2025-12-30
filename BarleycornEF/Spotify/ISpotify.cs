namespace Barleycorn.Spotify;

public interface ISpotify
{
    Task<IList<SpotifyPlaylist>> GetCurrentUserPlaylistsAsync(string accessToken, CancellationToken cancellationToken = default);

    Task<SpotifyPlaylist> GetPlaylistAsync(string accessToken, string playlistId, CancellationToken cancellationToken = default);
    
    Task<IList<SpotifyPlaylistTrack>> GetPlaylistTracksAsync(string accessToken, string playlistId, CancellationToken cancellationToken = default);

    Task<SpotifyAlbum> GetAlbumAsync(string accessToken, string albumId, CancellationToken cancellationToken = default);

    Task<SpotifyArtist> GetArtistAsync(string accessToken, string artistId, CancellationToken cancellationToken = default);
}