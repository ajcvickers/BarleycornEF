namespace Barleycorn.Data;

public class Track
{
    public Guid Id { get; set; }
    public string SpotifyId { get; set; } = null!;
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

    public Guid ReleaseId { get; set; }
    public Release Release { get; set; } = null!;
    public IList<Artist> Artists { get; } = new List<Artist>();
    public IList<PlaylistTrack> PlaylistTracks { get; } = new List<PlaylistTrack>();
}