# MoveCircle Mobile API

MoveCircle Mobile API is a .NET 10 modular monolith for a social media mobile app.

## Architecture

The solution is organized around independently owned modules that are composed by the API host:

- `src/MoveCircle.Api` - ASP.NET Core host, cross-cutting middleware, and module composition.
- `src/MoveCircle.Infrastructure.Media` - media storage abstraction implementation with local and Azure Blob providers.
- `src/MoveCircle.Infrastructure.SqlServer` - SQL Server connection factory and database initialization.
- `src/MoveCircle.SharedKernel` - small shared primitives that are safe for modules to depend on.
- `src/Modules/Advertising/MoveCircle.Modules.Advertising` - deals, sponsored content, races, and paid activity promotions.
- `src/Modules/Events/MoveCircle.Modules.Events` - public and group events that app users can join.
- `src/Modules/Groups/MoveCircle.Modules.Groups` - activity groups, memberships, admins, and join approvals.
- `src/Modules/Messaging/MoveCircle.Modules.Messaging` - direct chat, message requests, and follower-based messaging permissions.
- `src/Modules/Notifications/MoveCircle.Modules.Notifications` - user notifications and read state.
- `src/Modules/Posts/MoveCircle.Modules.Posts` - the first feature module for social posts.
- `src/Modules/Safety/MoveCircle.Modules.Safety` - buddy connections and time-limited location sharing.
- `src/Modules/TrainingPrograms/MoveCircle.Modules.TrainingPrograms` - race/activity training programs and cohorts.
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
- `GET /api/v1/users/me/profile`
- `PUT /api/v1/users/me/profile`
- `GET /api/v1/users/{id}/profile`
- `PUT /api/v1/users/me/profile-image`
- `GET /api/v1/users/me/profile-image`
- `GET /api/v1/users/{id}/profile-image`
- `POST /api/v1/users/me/following/{followedUserId}`
- `DELETE /api/v1/users/me/following/{followedUserId}`
- `GET /api/v1/users/me/followers`
- `GET /api/v1/users/me/following`
- `GET /api/v1/users/me/relationship`
- `GET /api/v1/users/{id}/followers`
- `GET /api/v1/users/{id}/following`
- `GET /api/v1/users/{id}/relationship`
- `GET /api/v1/users/me/sessions`
- `DELETE /api/v1/users/me/sessions/current`
- `DELETE /api/v1/users/me/sessions/{sessionId}`
- `POST /api/v1/users/me/sessions/revoke-others`

For local testing, sign-up returns the `setPasswordToken` and setup URL that a SendGrid email will eventually carry. Setting the first password also confirms the user's email address.

Password rules are configured under `Users:Password` in appsettings.

Profiles support public profile details without storing precise home coordinates. `broadLocation` is intended for city/suburb-level values such as `Cape Town`, `Strand`, or `Somerset West`. Users can choose whether profile fields such as bio, broad location, preferred activities, pace, and skill level are visible to other signed-in users.

Example profile update:

```json
{
  "displayName": "Sam Runner",
  "bio": "Trail runs before coffee.",
  "broadLocation": "Somerset West",
  "preferredActivities": ["Running", "Hiking"],
  "pace": "5:30 min/km easy pace",
  "skillLevel": "Intermediate",
  "visibility": {
    "showBio": true,
    "showBroadLocation": true,
    "showPreferredActivities": true,
    "showPace": false,
    "showSkillLevel": true
  }
}
```

Users can follow each other independently of group membership. Follow/unfollow reads the acting user from the bearer token; `followedUserId` is the other user being followed. The relationship endpoint returns follower/following counts plus whether the current signed-in user follows the target user and whether the target user follows them.

## Authentication

All module endpoints outside `Users` require bearer authentication. Sign in with `POST /api/v1/users/sign-in`, then paste the returned `sessionToken` into Swagger's **Authorize** dialog as the bearer token value.

The API applies a global fixed-window rate limit of 120 requests per minute per signed-in user or IP address.

## Posts API

- `GET /api/v1/posts`
- `GET /api/v1/posts/{id}`
- `POST /api/v1/posts`
- `GET /api/v1/posts/{id}/comments`
- `POST /api/v1/posts/{id}/comments`
- `PUT /api/v1/posts/{id}/reaction`
- `DELETE /api/v1/posts/{id}/reaction`
- `GET /api/v1/posts/{id}/media`
- `POST /api/v1/posts/{id}/media`
- `GET /api/v1/posts/{id}/media/{mediaId}`

`GET /api/v1/posts` is the signed-in user's feed. Posts from the current user and people they follow are ordered ahead of the general newest-first stream, and the response marks those posts with `isFavoredInFeed`.

Posts support `Public`, `Followers`, `Group`, and `Event` visibility. Followers posts are visible to users who follow the author. Group posts require an active group membership, and event posts require organizer or accepted participant access. Post media accepts the same image/video types as event media.

Example post:

```json
{
  "body": "Easy morning run from the beach #running",
  "visibility": "Group",
  "groupId": "00000000-0000-0000-0000-000000000000",
  "eventId": null,
  "mentionedUserIds": [],
  "hashtags": ["coffee-run"]
}
```

Reactions are currently `Like`, `Love`, `Cheer`, and `Support`.

## Events API

- `GET /api/v1/events`
- `GET /api/v1/events/{id}`
- `POST /api/v1/events`
- `POST /api/v1/events/{id}/join`
- `POST /api/v1/events/{id}/media`
- `GET /api/v1/events/{id}/media`
- `GET /api/v1/events/{id}/media/{mediaId}`
- `GET /api/v1/events/{id}/join-requests`
- `POST /api/v1/events/{id}/join-requests/{userId}/approve`
- `POST /api/v1/events/{id}/join-requests/{userId}/reject`
- `GET /api/v1/events/{id}/recap`
- `PUT /api/v1/events/{id}/recap`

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
  "sensitiveDetails": {
    "showLocationBeforeJoin": false,
    "showRouteBeforeJoin": false,
    "showMediaBeforeJoin": false
  },
  "startsAtUtc": "2026-05-15T06:00:00Z",
  "endsAtUtc": "2026-05-15T08:00:00Z",
  "capacity": 20
}
```

Event creation can configure `sensitiveDetails.showLocationBeforeJoin`, `showRouteBeforeJoin`, and `showMediaBeforeJoin`. When a field is hidden, it is only returned when the caller is the organizer, has joined the event, or is an active member of the group. Private event joins create pending requests that the event manager must approve.

Event media follows the same visibility rule. Uploading event media is limited to the event organizer or, for group events, an active group admin.

## Groups API

- `GET /api/v1/groups?activity=Running`
- `GET /api/v1/groups/my`
- `GET /api/v1/groups/{id}`
- `POST /api/v1/groups`
- `PUT /api/v1/groups/{id}/profile-image`
- `GET /api/v1/groups/{id}/profile-image`
- `POST /api/v1/groups/{id}/join`
- `DELETE /api/v1/groups/{id}/members/me`
- `GET /api/v1/groups/{id}/members`
- `GET /api/v1/groups/{id}/join-requests`
- `POST /api/v1/groups/{id}/join-requests/{userId}/approve`
- `POST /api/v1/groups/{id}/join-requests/{userId}/reject`
- `POST /api/v1/groups/{id}/admins/{userId}`

Groups support multiple activities such as `Running`, `Cycling`, and `Hiking`, and are classified as `Community`, `Organization`, or `Business`. The group creator is added as an `Admin`; admins can approve/reject join requests and promote active members to admin.

Leaving a group reads the leaving user from the bearer token. Pending join requests can be cancelled with the same endpoint. The last active admin must promote another admin before leaving.

## Chats API

- `GET /api/v1/chats/conversations`
- `POST /api/v1/chats/conversations`
- `GET /api/v1/chats/conversations/{id}/messages`
- `POST /api/v1/chats/conversations/{id}/messages`
- `GET /api/v1/chats/message-requests`
- `POST /api/v1/chats/message-requests/{id}/approve`
- `POST /api/v1/chats/message-requests/{id}/reject`

Starting a chat with someone the signed-in user follows creates an active conversation and sends the first message immediately. Starting a chat with someone they do not follow creates a pending message request; only the recipient can approve or reject it. Messages can only be added to active conversations.

## Advertising API

- `GET /api/v1/advertisements?activity=Running&activeOnly=true`
- `GET /api/v1/advertisements/{id}`
- `POST /api/v1/advertisements`
- `POST /api/v1/advertisements/{id}/activate`
- `POST /api/v1/advertisements/{id}/pause`
- `POST /api/v1/advertisements/{id}/archive`

Advertisement kinds include `Deal`, `PaidEvent`, `Race`, and `SponsoredGroupActivity`.

## Training Programs API

- `GET /api/v1/training-programs?activity=Running`
- `GET /api/v1/training-programs/{id}`
- `POST /api/v1/training-programs`
- `POST /api/v1/training-programs/{id}/join`
- `GET /api/v1/training-programs/{id}/join-requests`
- `POST /api/v1/training-programs/{id}/join-requests/{userId}/approve`
- `POST /api/v1/training-programs/{id}/join-requests/{userId}/reject`

Programs can be public, private, or attached to a group. Private program joins create pending requests.

## Safety API

- `GET /api/v1/safety/buddies`
- `POST /api/v1/safety/buddies/{buddyUserId}`
- `POST /api/v1/safety/buddies/{buddyUserId}/accept`
- `POST /api/v1/safety/buddies/{buddyUserId}/reject`
- `POST /api/v1/safety/location-shares`
- `GET /api/v1/safety/location-shares/active`
- `POST /api/v1/safety/location-shares/{id}/updates`
- `GET /api/v1/safety/location-shares/{id}/updates`
- `POST /api/v1/safety/location-shares/{id}/stop`

Location sharing is time-limited, requires an accepted buddy connection, and can be viewed only by the owner or recipient.

## Notifications API

- `GET /api/v1/notifications?unreadOnly=false`
- `POST /api/v1/notifications`
- `POST /api/v1/notifications/{id}/read`
- `POST /api/v1/notifications/push-devices`

Notifications support `InApp`, `Email`, `Sms`, and `Push` delivery records. External providers are represented in the data model and can be plugged into the delivery layer next.
