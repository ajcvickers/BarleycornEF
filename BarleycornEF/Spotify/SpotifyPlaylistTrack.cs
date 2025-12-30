namespace Barleycorn.Spotify;

public class SpotifyPlaylistTrack
{
    public string? AddedById { get; set; } = null!;
    public Uri? AddedByUri { get; set; } = null!;
    public string? AddedAt { get; set; }

    public string AlbumId { get; set; } = null!;
    public string AlbumName { get; set; } = null!;
    public int PopularityPercent { get; set; }
   
    public SpotifyTrack Track { get; set; } = null!;
}