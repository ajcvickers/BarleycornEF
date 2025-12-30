namespace Barleycorn.Spotify;

public class SpotifyPlaylist
{
    public string Id { get; set; } = null!;
    public Uri SpotifyUri { get; set; } = null!;
    public string Name { get; set; } = null!;

    public Uri TracksUri { get; set; } = null!;
    public int TrackCount { get; set; }

    public string Description { get; set; } = null!;
    public string SnapshotId { get; set; } = null!;
    public bool Public { get; set; }
    public bool Collaborative { get; set; }

    public IList<SpotifyImage> Images { get; } = new List<SpotifyImage>();

    public string OwnerId { get; set; } = null!;
    public Uri OwnerSpotifyUri { get; set; } = null!;
    public string OwnerName { get; set; } = null!;
}