namespace Barleycorn.Spotify;

public class SpotifyAlbum
{
    public string Id { get; set; } = null!;
    public Uri SpotifyUri { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string AlbumType { get; set; } = null!;

    public int TrackCount { get; set; }

    public string ReleaseDate { get; set; } = null!;
    public string ReleaseDatePrecision { get; set; } = null!;

    public string? Isrc { get; set; }
    public string? Ean { get; set; }
    public string? Upc { get; set; }
    
    public string Label { get; set; } = null!;
    public int PopularityPercent { get; set; }

    public IList<SpotifyImage> Images { get; } = new List<SpotifyImage>();
    public IList<SpotifySimplifiedArtist> Artists { get; } = new List<SpotifySimplifiedArtist>();
    public IList<SpotifyCopyright> Copyrights { get; } = new List<SpotifyCopyright>();
    public IList<SpotifyTrack> Tracks { get; } = new List<SpotifyTrack>();
    
    public class SpotifyCopyright
    {
        public string Text { get; set; } = null!;
        public string Type { get; set; } = null!;
    }
}