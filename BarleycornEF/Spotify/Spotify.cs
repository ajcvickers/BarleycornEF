using System.Net.Http.Headers;
using System.Text.Json;

namespace Barleycorn.Spotify;

public class Spotify(IHttpClientFactory httpClientFactory) : ISpotify
{
    private const string BaseUrl = "https://api.spotify.com/v1/";

    public async Task<IList<SpotifyPlaylist>> GetCurrentUserPlaylistsAsync(string accessToken,
        CancellationToken cancellationToken = default)
    {
        var url = "me/playlists?limit=50&offset=0";
        List<SpotifyPlaylist>? dtoPlaylists = null;

        do
        {
            using var json = await GetJsonAsync(url, accessToken, cancellationToken);
            
            var jsonRoot = json.RootElement;
            dtoPlaylists ??= new List<SpotifyPlaylist>(GetJsonInt(jsonRoot, "total"));

            foreach (var item in jsonRoot.GetProperty("items").EnumerateArray())
            {
                dtoPlaylists.Add(CreatePlaylist(item));
            }

            url = GetJsonNullableString(jsonRoot, "next");
        } while (url != null);

        return dtoPlaylists;
    }

    public async Task<SpotifyPlaylist> GetPlaylistAsync(
        string accessToken, string playlistId, CancellationToken cancellationToken = default)
    {
        using var json = await GetJsonAsync($"playlists/{playlistId}", accessToken, cancellationToken);

        return CreatePlaylist(json.RootElement);
    }

    public async Task<SpotifyArtist> GetArtistAsync(
        string accessToken, string artistId, CancellationToken cancellationToken = default)
    {
        using var json = await GetJsonAsync($"artists/{artistId}", accessToken, cancellationToken);

        return CreateArtist(json.RootElement);
    }

    public async Task<IList<SpotifyPlaylistTrack>> GetPlaylistTracksAsync(
        string accessToken, string playlistId, CancellationToken cancellationToken = default)
    {
        var url = $"playlists/{playlistId}/tracks?limit=100&offset=0";
        List<SpotifyPlaylistTrack>? dtoTracks = null;

        do
        {
            using var json = await GetJsonAsync(url, accessToken, cancellationToken);

            var jsonRoot = json.RootElement;
            dtoTracks ??= new List<SpotifyPlaylistTrack>(GetJsonInt(jsonRoot, "total"));

            foreach (var jsonItem in jsonRoot.GetProperty("items").EnumerateArray())
            {
                if (!jsonItem.TryGetProperty("track", out var jsonTrack) || jsonTrack.ValueKind == JsonValueKind.Null)
                {
                    // Sometimes a playlist entry can have a null track (e.g., removed/unavailable)
                    continue;
                }

                string? addedByUri = null;
                string? addedById = null;

                if (jsonItem.TryGetProperty("added_by", out var jsonAddedBy) &&
                    jsonAddedBy.ValueKind != JsonValueKind.Null)
                {
                    addedByUri = GetJsonString(jsonAddedBy, "uri");
                    addedById = GetJsonString(jsonAddedBy, "id");
                }

                var addedAt = GetJsonNullableString(jsonItem, "added_at");
                var popularity = GetJsonInt(jsonTrack, "popularity");

                var jsonAlbum = jsonTrack.GetProperty("album");
                var albumName = GetJsonString(jsonAlbum, "name");
                var albumId = GetJsonString(jsonAlbum, "id");

                var dtoTrack = CreateTrack(jsonTrack);

                var dtoPlaylistTrack = new SpotifyPlaylistTrack
                {
                    AddedById = addedById,
                    AddedByUri = addedByUri != null ? new Uri(addedByUri) : null,
                    AddedAt = addedAt,
                    AlbumId = albumId,
                    PopularityPercent = popularity,
                    AlbumName = albumName,
                    Track = dtoTrack,
                };

                dtoTracks.Add(dtoPlaylistTrack);
            }

            url = GetJsonNullableString(jsonRoot, "next");
        } while (url != null);

        return dtoTracks;
    }

    public async Task<SpotifyAlbum> GetAlbumAsync(
        string accessToken, string albumId, CancellationToken cancellationToken = default)
    {
        using var json = await GetJsonAsync($"albums/{albumId}", accessToken, cancellationToken);

        return CreateAlbum(json.RootElement);
    }

    private static SpotifyPlaylist CreatePlaylist(JsonElement jsonPlaylist)
    {
        var spotifyId = GetJsonString(jsonPlaylist, "id");
        var spotifyUri = GetJsonString(jsonPlaylist.GetProperty("external_urls"), "spotify");
        var name = GetJsonString(jsonPlaylist, "name");
        var description = jsonPlaylist.GetProperty("description").GetString() ?? "";
        var collaborative = GetJsonBool(jsonPlaylist, "collaborative");

        var jsonOwner = jsonPlaylist.GetProperty("owner");
        var ownerId = GetJsonString(jsonOwner, "id");
        var ownerSpotifyUri = new Uri(GetJsonString(jsonOwner.GetProperty("external_urls"), "spotify"));
        var ownerName = GetJsonString(jsonOwner, "display_name");
        
        var jsonTracks = jsonPlaylist.GetProperty("tracks");
        var tracksHref = GetJsonString(jsonTracks, "href");
        var tracksTotal = GetJsonInt(jsonTracks, "total");
        var @public = GetJsonBool(jsonPlaylist, "public");
        var snapshotId = GetJsonString(jsonPlaylist, "snapshot_id");

        var dtoPlaylist = new SpotifyPlaylist
        {
            Id = spotifyId,
            SpotifyUri = new Uri(spotifyUri),
            Name = name,
            TracksUri = new Uri(tracksHref),
            TrackCount = tracksTotal,
            Description = description,
            SnapshotId = snapshotId,
            OwnerId = ownerId,
            OwnerName =  ownerName,
            OwnerSpotifyUri = ownerSpotifyUri,
            Public = @public,
            Collaborative = collaborative,
        };

        foreach (var jsonImage in jsonPlaylist.GetProperty("images").EnumerateArray())
        {
            var width = GetJsonNullableInt(jsonImage, "width");
            var height = GetJsonNullableInt(jsonImage, "height");

            dtoPlaylist.Images.Add(new SpotifyImage
            {
                ImageUri = new Uri(GetJsonString(jsonImage, "url")),
                Width = width,
                Height = height
            });
        }

        return dtoPlaylist;
    }

    private static SpotifyArtist CreateArtist(JsonElement jsonArtist)
    {
        var spotifyId = GetJsonString(jsonArtist, "id");
        var spotifyUri = GetJsonString(jsonArtist.GetProperty("external_urls"), "spotify");
        var name = GetJsonString(jsonArtist, "name");
        var popularity = GetJsonInt(jsonArtist, "popularity");
        var totalFollowers = GetJsonInt(jsonArtist.GetProperty("followers"), "total");
        var genres = jsonArtist.GetProperty("genres").EnumerateArray().Select(e => e.GetString()!).ToArray();

        var dtoArtist = new SpotifyArtist
        {
            Id = spotifyId,
            SpotifyUri = new Uri(spotifyUri),
            Name = name,
            PopularityPercent =  popularity,
            FollowerCount = totalFollowers,
            Genres = genres,
        };

        foreach (var jsonImage in jsonArtist.GetProperty("images").EnumerateArray())
        {
            var width = GetJsonNullableInt(jsonImage, "width");
            var height = GetJsonNullableInt(jsonImage, "height");

            dtoArtist.Images.Add(new SpotifyImage
            {
                ImageUri = new Uri(GetJsonString(jsonImage, "url")),
                Width = width,
                Height = height
            });
        }

        return dtoArtist;
    }

    private static SpotifyAlbum CreateAlbum(JsonElement jsonAlbum)
    {
        var spotifyId = GetJsonString(jsonAlbum, "id");
        var spotifyUri = GetJsonString(jsonAlbum.GetProperty("external_urls"), "spotify");
        var name = GetJsonString(jsonAlbum, "name");
        var type = GetJsonString(jsonAlbum, "album_type");
        var label = GetJsonString(jsonAlbum, "label");
        var popularity = GetJsonInt(jsonAlbum, "popularity");
        var releaseDate = GetJsonString(jsonAlbum, "release_date");
        var releaseDatePrecision = GetJsonString(jsonAlbum, "release_date_precision");
        var tracksTotal = GetJsonInt(jsonAlbum, "total_tracks");

        var jsonIds = jsonAlbum.GetProperty("external_ids");
        var isrc = GetJsonNullableString(jsonIds, "isrc");
        var ean = GetJsonNullableString(jsonIds, "ean");
        var upc = GetJsonNullableString(jsonIds, "upc");

        var dtoAlbum = new SpotifyAlbum
        {
            Id = spotifyId,
            SpotifyUri = new Uri(spotifyUri),
            Name = name,
            AlbumType = type,
            TrackCount = tracksTotal,
            ReleaseDate = releaseDate,
            ReleaseDatePrecision = releaseDatePrecision,
            Isrc = isrc,
            Ean = ean,
            Upc = upc,
            Label = label,
            PopularityPercent =  popularity,
        };

        foreach (var jsonImage in jsonAlbum.GetProperty("images").EnumerateArray())
        {
            var width = GetJsonNullableInt(jsonImage, "width");
            var height = GetJsonNullableInt(jsonImage, "height");

            dtoAlbum.Images.Add(new SpotifyImage
            {
                ImageUri = new Uri(GetJsonString(jsonImage, "url")),
                Width = width,
                Height = height
            });
        }
        
        foreach (var jsonArtist in jsonAlbum.GetProperty("artists").EnumerateArray())
        {
            dtoAlbum.Artists.Add(new SpotifySimplifiedArtist
            {
                Id = GetJsonString(jsonArtist, "id"),
                SpotifyUri = new Uri(GetJsonString(jsonArtist.GetProperty("external_urls"), "spotify")),
                Name = GetJsonString(jsonArtist, "name"),
            });
        }

        foreach (var jsonCopyright in jsonAlbum.GetProperty("copyrights").EnumerateArray())
        {
            dtoAlbum.Copyrights.Add(new SpotifyAlbum.SpotifyCopyright
            {
                Text = GetJsonString(jsonCopyright, "text"),
                Type = GetJsonString(jsonCopyright, "type"),
            });
        }

        foreach (var jsonTrack in jsonAlbum.GetProperty("tracks").GetProperty("items").EnumerateArray())
        {
            dtoAlbum.Tracks.Add(CreateTrack(jsonTrack));
        }

        return dtoAlbum;
    }

    private static SpotifyTrack CreateTrack(JsonElement jsonTrack)
    {
        var spotifyId = GetJsonString(jsonTrack, "id");
        var spotifyUri = GetJsonString(jsonTrack.GetProperty("external_urls"), "spotify");
        var trackNumber = GetJsonInt(jsonTrack, "track_number");
        var name = GetJsonString(jsonTrack, "name");
        var durationMs = GetJsonInt(jsonTrack, "duration_ms");
        var @explicit = GetJsonBool(jsonTrack, "explicit");
        var discNumber = GetJsonInt(jsonTrack, "disc_number");
        var previewUri = GetJsonNullableString(jsonTrack, "preview_url");

        var dtoTrack = new SpotifyTrack
        {
            Id = spotifyId,
            SpotifyUri = new Uri(spotifyUri),
            Name = name,
            DurationMs = durationMs,
            Explicit = @explicit,
            TrackNumber = trackNumber,
            DiscNumber = discNumber,
            PreviewUri = previewUri != null ? new Uri(previewUri) : null,
        };

        if (jsonTrack.TryGetProperty("external_ids", out var jsonIds))
        {
            dtoTrack.Isrc = GetJsonNullableString(jsonIds, "isrc");
            dtoTrack.Ean = GetJsonNullableString(jsonIds, "ean");
            dtoTrack.Upc = GetJsonNullableString(jsonIds, "upc");
        }

        foreach (var jsonArtist in jsonTrack.GetProperty("artists").EnumerateArray())
        {
            dtoTrack.Artists.Add(new SpotifySimplifiedArtist
            {
                Id = GetJsonString(jsonArtist, "id"),
                SpotifyUri = new Uri(GetJsonString(jsonArtist.GetProperty("external_urls"), "spotify")),
                Name = GetJsonString(jsonArtist, "name"),
            });
        }

        return dtoTrack;
    }

    private async Task<JsonDocument> GetJsonAsync(string relativePath, string accessToken, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(new Uri(BaseUrl), relativePath));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var httpClient = httpClientFactory.CreateClient();
        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var jsonDocument = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return jsonDocument;
    }

    private static string GetJsonString(JsonElement element, string propertyName)
        => element.GetProperty(propertyName).GetString()!;

    private static bool GetJsonBool(JsonElement element, string propertyName)
        => element.GetProperty(propertyName).GetBoolean();

    private static int GetJsonInt(JsonElement element, string propertyName)
        => element.GetProperty(propertyName).GetInt32();

    private static int? GetJsonNullableInt(JsonElement json, string propertyName)
        => json.TryGetProperty(propertyName, out var value) && value.ValueKind != JsonValueKind.Null
            ? value.GetInt32()
            : null;

    private static string? GetJsonNullableString(JsonElement json, string propertyName)
        => json.TryGetProperty(propertyName, out var value) && value.ValueKind != JsonValueKind.Null
            ? value.GetString()
            : null;

}