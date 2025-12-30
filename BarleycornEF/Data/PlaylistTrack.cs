namespace Barleycorn.Data;

public class PlaylistTrack
{
    public Guid Id { get; set; }
    public double? Popularity { get; set; }
    public string SpotifyAlbumId { get; set; } = null!;
    public string AlbumName { get; set; } = null!;

    public Guid PlaylistId { get; set; }
    public Playlist Playlist { get; set; } = null!;

    public Guid TrackId { get; set; }
    public Track Track { get; set; } = null!;
}