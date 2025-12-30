Based on the `DbBarleycorn` DbContext and the entity classes in the `BarleycornEF/Data` namespace, here is a diagram showing the entities and their relationships.

### DbBarleycorn Entity Relationship Diagram

```mermaid
classDiagram
    class User {
        Guid Id
        String DisplayName
        String Email
        String SpotifyId
    }

    class Artist {
        Guid Id
        String Name
        String SpotifyId
        String[] Genres
        Double Popularity
    }

    class Release {
        Guid Id
        String Name
        String SpotifyId
        ReleaseType Type
        DateTime ReleaseDate
    }

    class Track {
        Guid Id
        String Name
        String SpotifyId
        Int DurationMs
        Int TrackNumber
    }

    class Playlist {
        Guid Id
        String Name
        String SpotifyId
        Boolean Public
    }

    class PlaylistTrack {
        Guid Id
        Double Popularity
    }

    class Image {
        Uri ImageUri
        Int Width
        Int Height
    }

    class Copyright {
        Guid Id
        String Text
        String Type
    }

    %% Relationships from DbBarleycorn.OnModelCreating and navigation properties

    %% One-to-Many
    Playlist "1" -- "*" PlaylistTrack : Tracks
    Track "1" -- "*" PlaylistTrack : PlaylistTracks
    Release "1" -- "*" Track : Tracks
    Release "1" -- "*" Copyright : Copyrights
    User "1" -- "*" Playlist : OwnedPlaylists

    %% Many-to-Many
    User "*" -- "*" Playlist : SavedPlaylists / SavedBy
    User "*" -- "*" Artist : SavedArtists / SavedBy
    User "*" -- "*" Release : SavedReleases / SavedBy
    Artist "*" -- "*" Release : Releases / Artists
    Artist "*" -- "*" Track : Tracks / Artists

    %% Shared Type Entities (Images)
    Artist "1" -- "*" Image : ArtistImages
    Release "1" -- "*" Image : ReleaseImages
    Playlist "1" -- "*" Image : PlaylistImages

```

### Summary of Relationships

- **Users**: Can own multiple `Playlists` and save multiple `Playlists`, `Artists`, and `Releases` (Many-to-Many).
- **Artists**: Have a many-to-many relationship with `Releases` and `Tracks`.
- **Releases**: Contain multiple `Tracks` (One-to-Many) and have many-to-many relationships with `Artists`. They also have `Copyrights`.
- **Tracks**: Belong to a `Release` and can appear in multiple `Playlists` via the `PlaylistTrack` join entity.
- **Playlists**: Owned by a `User`, contain `PlaylistTracks`, and can be saved by multiple `Users`.
- **Images**: A shared type entity used by `Artist`, `Release`, and `Playlist` to store associated imagery. Each has its own mapping table (`ArtistImages`, `ReleaseImages`, `PlaylistImages`) as configured in `DbBarleycorn`.