namespace Barleycorn.Data;

public class Release
{
    public Guid Id { get; set; }
    public string SpotifyId { get; set; } = null!;
    public Uri SpotifyUri { get; set; } = null!;
    public string Name { get; set; } = null!;
    public ReleaseType Type { get; set; }

    public int TrackCount { get; set; }
    public DateTime ReleaseDate { get; set; }
    public DatePrecision ReleaseDatePrecision { get; set; }
    public string Label { get; set; } = null!;
    public double Popularity { get; set; }
    
    public string? Isrc { get; set; }
    public string? Ean { get; set; }
    public string? Upc { get; set; }
    
    public IList<User> SavedBy { get; } = new List<User>();
    public IList<Copyright> Copyrights { get; private set; } = new List<Copyright>();
    public IList<Image> Images { get; private set; } = new List<Image>();
    public IList<Artist> Artists { get; } = new List<Artist>();
    public IList<Track> Tracks { get; } = new List<Track>();

    public class Copyright
    {
        public Guid Id { get; set; }
        public string Text { get; set; } = null!;
        public string Type { get; set; } = null!;
    }
    
    public enum DatePrecision
    {
        Year,
        Month,
        Day,
    }
}