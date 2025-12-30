using Microsoft.EntityFrameworkCore;

namespace Barleycorn.Data;

public class DbBarleycorn(DbContextOptions<DbBarleycorn> options)
    : DbContext(options)
{
    public DbSet<User> Users { get; set; }
    public DbSet<Release> Releases { get; set; }
    public DbSet<Playlist> Playlists { get; set; }
    public DbSet<Artist> Artists { get; set; }
    public DbSet<Track> Tracks { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.SharedTypeEntity<Image>("ArtistImages", b =>
        {
            b.HasOne<Artist>().WithMany(e => e.Images);
            b.HasKey(nameof(Image.ImageUri), "ArtistId");
        });
        
        modelBuilder.SharedTypeEntity<Image>("ReleaseImages", b =>
        {
            b.HasOne<Release>().WithMany(e => e.Images);
            b.HasKey(nameof(Image.ImageUri), "ReleaseId");
        });
        
        modelBuilder.SharedTypeEntity<Image>("PlaylistImages", b =>
        {
            b.HasOne<Playlist>().WithMany(e => e.Images);
            b.HasKey(nameof(Image.ImageUri), "PlaylistId");
        });
        
        modelBuilder.Entity<Release>(b =>
        {
            b.HasMany(e => e.Copyrights);
            b.HasMany(e => e.SavedBy).WithMany(e => e.SavedReleases);
        });

        modelBuilder.Entity<Artist>(b =>
        {
            b.HasMany(e => e.SavedBy).WithMany(e => e.SavedArtists);
        });

        modelBuilder.Entity<Playlist>(b =>
        {
            b.HasOne(e => e.Owner).WithMany(e => e.OwnedPlaylists);
            b.HasMany(e => e.SavedBy).WithMany(e => e.SavedPlaylists);
        });
    }
}