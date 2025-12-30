namespace Barleycorn.Spotify;

public class SpotifyTrack
{
    public string Id { get; set; } = null!;
    public Uri SpotifyUri { get; set; } = null!;
    public string Name { get; set; } = null!;

    public int DurationMs { get; set; }
    public bool Explicit { get; set; }
    public int TrackNumber { get; set; }
    public int DiscNumber { get; set; }
    public Uri? PreviewUri { get; set; }

    public string? Isrc { get; set; }
    public string? Ean { get; set; }
    public string? Upc { get; set; }

    public IList<SpotifySimplifiedArtist> Artists { get; } = new List<SpotifySimplifiedArtist>();
}