# MoveCircle Mobile API

MoveCircle Mobile API is a .NET 10 modular monolith for a social media mobile app.

## Architecture

The solution is organized around independently owned modules that are composed by the API host:

- `src/MoveCircle.Api` - ASP.NET Core host, cross-cutting middleware, and module composition.
- `src/MoveCircle.Infrastructure.SqlServer` - SQL Server connection factory and database initialization.
- `src/MoveCircle.SharedKernel` - small shared primitives that are safe for modules to depend on.
- `src/Modules/Events/MoveCircle.Modules.Events` - public and group events that app users can join.
- `src/Modules/Notifications/MoveCircle.Modules.Notifications` - user notifications and read state.
- `src/Modules/Posts/MoveCircle.Modules.Posts` - the first feature module for social posts.

Each module owns its domain, application contracts, persistence abstractions, infrastructure wiring, and endpoints. The API project references modules and calls their registration methods.

## Local Database

The development connection string targets SQL Server LocalDB:

```text
Server=(localdb)\MSSQLLocalDB;Database=MoveCircleMobile;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True
```

Open SSMS and connect to:

```text
(localdb)\MSSQLLocalDB
```

The API creates the `MoveCircleMobile` database and module schemas/tables on startup when `Database:AutoInitialize` is `true`.

## Run

```powershell
dotnet restore --configfile NuGet.Config
dotnet run --project src/MoveCircle.Api/MoveCircle.Api.csproj --no-restore
```

## Swagger

When running locally in Development, open:

```text
http://localhost:5153/swagger
```

You can also browse to `http://localhost:5153/docs`, which redirects to Swagger UI.

## Posts API

- `GET /api/v1/posts`
- `GET /api/v1/posts/{id}`
- `POST /api/v1/posts`

## Events API

- `GET /api/v1/events`
- `GET /api/v1/events/{id}`
- `POST /api/v1/events`
- `POST /api/v1/events/{id}/join`

Events can be `Public` or `Group`. Group events require a `groupId`.

## Notifications API

- `GET /api/v1/notifications?recipientId={userId}&unreadOnly=false`
- `POST /api/v1/notifications`
- `POST /api/v1/notifications/{id}/read`
