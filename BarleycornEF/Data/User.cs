namespace Barleycorn.Data;

public class User(string displayName, string email)
{
    public Guid Id { get; set; }
    public string? GoogleId { get; set; }
    public string? MicrosoftId { get; set; }
    public string? GithubId { get; set; }
    
    public string? SpotifyId { get; set; }
    
    public string DisplayName { get; set; } = displayName;
    public string Email { get; set; } = email;

    public IList<Playlist> SavedPlaylists { get; } = new List<Playlist>();
    public IList<Artist> SavedArtists { get; } = new List<Artist>();
    public IList<Release> SavedReleases { get; } = new List<Release>();
    public IList<Track> SavedTracks { get; } = new List<Track>();
    public IList<Playlist> OwnedPlaylists { get; } = new List<Playlist>();
}
