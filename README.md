# MoveCircle Mobile API

MoveCircle Mobile API is a .NET 10 modular monolith for a social media mobile app.

## Architecture

The solution is organized around independently owned modules that are composed by the API host:

- `src/MoveCircle.Api` - ASP.NET Core host, cross-cutting middleware, and module composition.
- `src/MoveCircle.Infrastructure.Media` - media storage abstraction implementation with local and Azure Blob providers.
- `src/MoveCircle.Infrastructure.SqlServer` - SQL Server connection factory and database initialization.
- `src/MoveCircle.SharedKernel` - small shared primitives that are safe for modules to depend on.
- `src/Modules/Events/MoveCircle.Modules.Events` - public and group events that app users can join.
- `src/Modules/Groups/MoveCircle.Modules.Groups` - activity groups, memberships, admins, and join approvals.
- `src/Modules/Notifications/MoveCircle.Modules.Notifications` - user notifications and read state.
- `src/Modules/Posts/MoveCircle.Modules.Posts` - the first feature module for social posts.
- `src/Modules/Users/MoveCircle.Modules.Users` - sign-up, password setup, sign-in, password reset, and email confirmation.

Each module owns its domain/application contracts, EF Core persistence, migrations, infrastructure wiring, and endpoints. The API project references modules and calls their registration methods.

## Local Database

The base connection string targets SQL Server LocalDB:

```text
Server=(localdb)\MSSQLLocalDB;Database=MoveCircleMobile;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True
```

Open SSMS and connect to:

```text
(localdb)\MSSQLLocalDB
```

`appsettings.Development.json` can override this for a local SQL Server instance. The API applies each module's EF Core migrations on startup when `Database:AutoInitialize` is `true`.

## Media Storage

Local development stores uploaded media under `App_Data/Media`. To switch to Azure Blob Storage, set:

```json
{
  "Media": {
    "Provider": "AzureBlob",
    "Azure": {
      "ConnectionString": "<your-storage-connection-string>",
      "ContainerName": "movecircle-media"
    }
  }
}
```

Profile images accept JPEG, PNG, WebP, or GIF files up to 5 MB. Event media accepts JPEG, PNG, WebP, GIF, MP4, MOV, or WebM files up to 200 MB.

## Run

```powershell
dotnet restore --configfile NuGet.Config
dotnet run --project src/MoveCircle.Api/MoveCircle.Api.csproj --no-restore
```

Visual Studio has a `MoveCircle.Api (Swagger)` launch profile that opens Swagger directly.

## Swagger

When running locally in Development, open:

```text
http://localhost:5153/swagger
```

You can also browse to `http://localhost:5153/docs`, which redirects to Swagger UI.

## Users API

- `POST /api/v1/users/sign-up`
- `POST /api/v1/users/set-password`
- `POST /api/v1/users/sign-in`
- `POST /api/v1/users/password-reset/request`
- `POST /api/v1/users/password-reset/confirm`
- `POST /api/v1/users/email-confirmation/request`
- `POST /api/v1/users/email-confirmation/confirm`
- `PUT /api/v1/users/me/profile-image`
- `GET /api/v1/users/me/profile-image`
- `GET /api/v1/users/{id}/profile-image`

For local testing, sign-up returns the `setPasswordToken` and setup URL that a SendGrid email will eventually carry. Setting the first password also confirms the user's email address.

Password rules are configured under `Users:Password` in appsettings.

## Authentication

All module endpoints outside `Users` require bearer authentication. Sign in with `POST /api/v1/users/sign-in`, then paste the returned `sessionToken` into Swagger's **Authorize** dialog as the bearer token value.

## Posts API

- `GET /api/v1/posts`
- `GET /api/v1/posts/{id}`
- `POST /api/v1/posts`

## Events API

- `GET /api/v1/events`
- `GET /api/v1/events/{id}`
- `POST /api/v1/events`
- `POST /api/v1/events/{id}/join`
- `POST /api/v1/events/{id}/media`
- `GET /api/v1/events/{id}/media`
- `GET /api/v1/events/{id}/media/{mediaId}`

Events can be `Public`, `Private`, or `Group`. Group events require a `groupId` and must be created by a group admin.

Event creation supports a sensitive route/location section:

```json
{
  "title": "Saturday long run",
  "description": "Easy social pace.",
  "visibility": "Group",
  "groupId": "00000000-0000-0000-0000-000000000000",
  "locationName": "Trailhead",
  "startingLocation": {
    "name": "Main gate",
    "latitude": -33.9249,
    "longitude": 18.4241,
    "address": "Main Road"
  },
  "routeGeoJson": null,
  "startsAtUtc": "2026-05-15T06:00:00Z",
  "endsAtUtc": "2026-05-15T08:00:00Z",
  "capacity": 20
}
```

`locationName`, `startingLocation`, and `routeGeoJson` are returned for public events. For private/group events they are only returned when the caller is the organizer, has joined the event, or is an active member of the group.

Event media follows the same visibility rule. Uploading event media is limited to the event organizer or, for group events, an active group admin.

## Groups API

- `GET /api/v1/groups?activity=Running`
- `GET /api/v1/groups/my`
- `GET /api/v1/groups/{id}`
- `POST /api/v1/groups`
- `PUT /api/v1/groups/{id}/profile-image`
- `GET /api/v1/groups/{id}/profile-image`
- `POST /api/v1/groups/{id}/join`
- `GET /api/v1/groups/{id}/members`
- `GET /api/v1/groups/{id}/join-requests`
- `POST /api/v1/groups/{id}/join-requests/{userId}/approve`
- `POST /api/v1/groups/{id}/join-requests/{userId}/reject`
- `POST /api/v1/groups/{id}/admins/{userId}`

Groups support multiple activities such as `Running`, `Cycling`, and `Hiking`. The group creator is added as an `Admin`; admins can approve/reject join requests and promote active members to admin.

## Notifications API

- `GET /api/v1/notifications?recipientId={userId}&unreadOnly=false`
- `POST /api/v1/notifications`
- `POST /api/v1/notifications/{id}/read`
