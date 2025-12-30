# BarleycornEF

This project uses Entity Framework Core with PostgreSQL.

## Database Initialization

To initialize the database, run the following command in the terminal:

```bash
dotnet ef database update
```

## Configuration

The following configuration keys are required for database and authentication. These should be set in user-secrets for the app.

### Database
- `ConnectionStrings:Postgres`: The connection string for your PostgreSQL database.

### Authentication

At least one of:

- Google
  - `Authentication:Google:ClientId`
  - `Authentication:Google:ClientSecret`

- GitHub
  - `Authentication:GitHub:ClientId`
  - `Authentication:GitHub:ClientSecret`

- Microsoft
  - `Authentication:Microsoft:ClientId`
  - `Authentication:Microsoft:ClientSecret`

For Spotify import/.export only:

- Spotify
  - `Authentication:Spotify:ClientId`
  - `Authentication:Spotify:ClientSecret`
