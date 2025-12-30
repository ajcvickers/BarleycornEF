namespace Barleycorn.Data;

public class Playlist
{
    public Guid Id { get; set; }
    public string SpotifyId { get; set; } = null!;
    public Uri SpotifyUri { get; set; } = null!;
    public string SpotifySnapshotId { get; set; } = null!;

    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public int TrackCount { get; set; }
    public bool Public { get; set; }
    public bool Collaborative { get; set; }

    public User? Owner { get; set; }
    public IList<User> SavedBy { get; } = new List<User>();
    public IList<Image> Images { get; private set; } = new List<Image>();
    public IList<PlaylistTrack> Tracks { get; } = new List<PlaylistTrack>();
}