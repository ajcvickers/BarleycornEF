namespace Barleycorn.Data;

public class Artist
{
    public Guid Id { get; set; }
    public string SpotifyId { get; set; } = null!;
    public Uri SpotifyUri { get; set; } = null!;
    public string Name { get; set; } = null!;
    
    public long FollowerCount { get; set; }
    public string[] Genres { get; set; } = null!;
    public double Popularity { get; set; }

    public IList<User> SavedBy { get; } = new List<User>();
    public IList<Track> Tracks { get; } = new List<Track>();
    public IList<Release> Releases { get; } = new List<Release>();
    public IList<Image> Images { get; private set; } = new List<Image>();
}