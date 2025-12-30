namespace Barleycorn.Spotify;

public class SpotifyArtist
{
    public string Id { get; set; } = null!;
    public Uri SpotifyUri { get; set; } = null!;
    public string Name { get; set; } = null!;

    public long FollowerCount { get; set; }
    public string[] Genres { get; set; } = null!;
    public int PopularityPercent { get; set; }

    public IList<SpotifyImage> Images { get; } = new List<SpotifyImage>();
}