using Barleycorn.Data;
using Microsoft.EntityFrameworkCore;

namespace Barleycorn.Spotify;

public class SpotifyImporter(ISpotify spotify, IDbContextFactory<DbBarleycorn> dbFactory) : ISpotifyImporter
{
    public async Task<Playlist> ImportPlaylistAsync(string accessToken, string playlistId, Guid userId, CancellationToken cancellationToken = default)
    {
        var dtoPlaylist = await spotify.GetPlaylistAsync(accessToken, playlistId, cancellationToken);
        var dtoPlaylistTracks = await spotify.GetPlaylistTracksAsync(accessToken, playlistId, cancellationToken: cancellationToken);

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        
        var user = await db.Users
            .Include(e => e.SavedPlaylists)
            .Include(e => e.OwnedPlaylists)
            .SingleAsync(u => u.Id == userId, cancellationToken: cancellationToken);

        var playlist = await db.Playlists
            .Include(e => e.Tracks).ThenInclude(e => e.Track)
            .Include(e => e.Images)
            .Where(e => e.SavedBy.Contains(user))
            .FirstOrDefaultAsync(e => e.SpotifyId == playlistId, cancellationToken: cancellationToken);

        if (playlist == null)
        {
            playlist = new Playlist();

            playlist.SpotifyId = playlistId;
            playlist.Name = dtoPlaylist.Name;
            playlist.Description = dtoPlaylist.Description;
            playlist.SpotifyUri = dtoPlaylist.SpotifyUri;
            playlist.TrackCount = dtoPlaylist.TrackCount;
            playlist.Public = dtoPlaylist.Public;
            playlist.Collaborative = dtoPlaylist.Collaborative;
            playlist.SpotifySnapshotId = dtoPlaylist.SnapshotId;
            
            db.Add(playlist);
        }

        if (!user.SavedPlaylists.Contains(playlist))
        {
            user.SavedPlaylists.Add(playlist);
        }

        if (!user.OwnedPlaylists.Contains(playlist))
        {
            var owner = await db.Users
                .Include(e => e.OwnedPlaylists)
                .FirstOrDefaultAsync(u => u.SpotifyId == dtoPlaylist.OwnerId, cancellationToken: cancellationToken);
            
            if (owner != null)
            {
                owner.OwnedPlaylists.Add(playlist);
            }
        }
        
        var existingPlaylistTracks =  playlist.Tracks.ToList();

        foreach (var dtoPlaylistTrack in dtoPlaylistTracks)
        {
            var trackSpotifyId = dtoPlaylistTrack.Track.Id;
            var found = existingPlaylistTracks.FirstOrDefault(e => e.Track.SpotifyId == trackSpotifyId);
            if (found != null)
            {
                existingPlaylistTracks.Remove(found);
            }
            else
            {
                var albumSpotifyId = dtoPlaylistTrack.AlbumId;
                var playlistTrack = new PlaylistTrack
                {
                    Popularity = dtoPlaylistTrack.PopularityPercent / 100.0,
                    SpotifyAlbumId = albumSpotifyId,
                    AlbumName = dtoPlaylistTrack.AlbumName
                };

                var track = await GetOrCreateTrack(db, dtoPlaylistTrack.Track);

                playlistTrack.Track = track;

                var release = db.Releases.Local.FirstOrDefault(e => e.SpotifyId == albumSpotifyId)
                              ?? await db.Releases.FirstOrDefaultAsync(e => e.SpotifyId == albumSpotifyId, cancellationToken: cancellationToken);

                if (release == null)
                {
                    release = new Release();
                    
                    var dtoAlbum = await spotify.GetAlbumAsync(accessToken, albumSpotifyId, cancellationToken: cancellationToken);
                    
                    release.SpotifyId = albumSpotifyId;
                    release.SpotifyUri = dtoAlbum.SpotifyUri;
                    release.Name = dtoAlbum.Name;
                    release.TrackCount = dtoAlbum.TrackCount;
                    release.Label = dtoAlbum.Label;
                    release.Popularity = dtoAlbum.PopularityPercent / 100.0;
                    release.Isrc = dtoAlbum.Isrc;
                    release.Ean = dtoAlbum.Ean;
                    release.Upc = dtoAlbum.Upc;

                    release.Type = dtoAlbum.AlbumType switch
                    {
                        "album" => ReleaseType.Album,
                        "single" => ReleaseType.Single,
                        "compilation" => ReleaseType.Compilation,
                        _ => ReleaseType.Unknown
                    };
                
                    release.ReleaseDatePrecision = dtoAlbum.ReleaseDatePrecision switch
                    {
                        "year" => Release.DatePrecision.Year,
                        "month" => Release.DatePrecision.Month,
                        "day" => Release.DatePrecision.Day,
                        _ => Release.DatePrecision.Year
                    };

                    release.ReleaseDate = (release.ReleaseDatePrecision switch
                    {
                        Release.DatePrecision.Year => new DateTime(int.Parse(dtoAlbum.ReleaseDate), 1, 1),
                        _ => DateTime.Parse(dtoAlbum.ReleaseDate)
                    }).ToUniversalTime();
                
                    foreach (var copyright in dtoAlbum.Copyrights)
                    {
                        release.Copyrights.Add(new() { Text = copyright.Text, Type = copyright.Type});
                    }

                    foreach (var dtoSimpleArtist in dtoAlbum.Artists)
                    {
                        release.Artists.Add(await GetOrCreateArtist(db, dtoSimpleArtist.Id));
                    }

                    UpdateImages(dtoAlbum.Images, release.Images);

                    foreach (var dtoAlbumTrack in dtoAlbum.Tracks)
                    {
                        var releaseTrack = await GetOrCreateTrack(db, dtoAlbumTrack);
                        if (!release.Tracks.Contains(releaseTrack))
                        {
                            release.Tracks.Add(releaseTrack);
                        }
                    }
                    
                    db.Add(release);
                }
                else
                {
                    await db.Entry(release).Collection(b => b.SavedBy).LoadAsync(cancellationToken);
                }
                
                playlistTrack.Track.Release = release;

                foreach (var dtoSimpleArtist in dtoPlaylistTrack.Track.Artists)
                {
                    var artist = await GetOrCreateArtist(db, dtoSimpleArtist.Id);

                    if (!playlistTrack.Track.Artists.Contains(artist))
                    {
                        playlistTrack.Track.Artists.Add(artist);
                    }
                }
                
                playlist.Tracks.Add(playlistTrack);

                if (!release.SavedBy.Contains(user))
                {
                    release.SavedBy.Add(user);
                }
            }
        }

        foreach (var removedTrack in existingPlaylistTracks)
        {
            playlist.Tracks.Remove(removedTrack);
        }

        UpdateImages(dtoPlaylist.Images, playlist.Images);

        await db.SaveChangesAsync(cancellationToken);

        return playlist;

        async Task<Artist> GetOrCreateArtist(DbBarleycorn db, string artistSpotifyId)
        {
            var artist = db.Artists.Local.FirstOrDefault(e => e.SpotifyId == artistSpotifyId)
                ?? await db.Artists.FirstOrDefaultAsync(e => e.SpotifyId == artistSpotifyId, cancellationToken: cancellationToken);
            
            if (artist == null)
            {
                artist = new Artist();
                        
                var dtoArtist = await spotify.GetArtistAsync(accessToken, artistSpotifyId, cancellationToken: cancellationToken);
                        
                artist.SpotifyId = dtoArtist.Id;
                artist.Name = dtoArtist.Name;
                artist.SpotifyUri = dtoArtist.SpotifyUri;
                artist.FollowerCount = dtoArtist.FollowerCount;
                artist.Genres = dtoArtist.Genres;
                artist.Popularity = dtoArtist.PopularityPercent / 100.0;

                UpdateImages(dtoArtist.Images, artist.Images);
                
                db.Add(artist);
            }
            else
            {
                await db.Entry(artist).Collection(b => b.Images).LoadAsync(cancellationToken);
                await db.Entry(artist).Collection(b => b.SavedBy).LoadAsync(cancellationToken);
            }
            
            if (!artist.SavedBy.Contains(user))
            {
                artist.SavedBy.Add(user);
            }

            return artist;
        }

        async Task<Track> GetOrCreateTrack(DbBarleycorn db, SpotifyTrack dtoTrack)
        {
            var trackSpotifyId = dtoTrack.Id;
            var track = db.Tracks.Local.FirstOrDefault(e => e.SpotifyId == trackSpotifyId)
                        ?? await db.Tracks.FirstOrDefaultAsync(e => e.SpotifyId == trackSpotifyId, cancellationToken: cancellationToken);

            if (track == null)
            {
                track = new Track
                {
                    SpotifyId = trackSpotifyId,
                    SpotifyUri = dtoTrack.SpotifyUri,
                    Name = dtoTrack.Name,
                    DurationMs = dtoTrack.DurationMs,
                    TrackNumber = dtoTrack.TrackNumber,
                    DiscNumber = dtoTrack.DiscNumber,
                    Explicit = dtoTrack.Explicit,
                    PreviewUri = dtoTrack.PreviewUri,
                    Isrc = dtoTrack.Isrc,
                    Ean = dtoTrack.Ean,
                    Upc = dtoTrack.Upc,
                };
                
                db.Add(track);
            }
            else
            {
                await db.Entry(track).Collection(e => e.Artists).LoadAsync(cancellationToken);
                await db.Entry(track).Reference(e => e.Release).LoadAsync(cancellationToken);
            }
            
            foreach (var dtoSimpleArtist in dtoTrack.Artists)
            {
                var artist = await GetOrCreateArtist(db, dtoSimpleArtist.Id);

                if (!track.Artists.Contains(artist))
                {
                    track.Artists.Add(artist);
                }
            }

            return track;
        }

        static void UpdateImages(IList<SpotifyImage> dtoImages, IList<Image> images)
        {
            var existingImages = images.ToList();
            foreach (var dtoImage in dtoImages)
            {
                var found = images.FirstOrDefault(e => e.ImageUri == dtoImage.ImageUri);
                if (found == null)
                {
                    images.Add(new()
                        { ImageUri = dtoImage.ImageUri, Height = dtoImage.Height, Width = dtoImage.Width });
                }
                else
                {
                    existingImages.Remove(found);
                }
            }
            foreach (var existingImage in existingImages)
            {
                images.Remove(existingImage);
            }
        }
    }
}