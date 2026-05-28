using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MoveCircle.Modules.Groups.Application;
using MoveCircle.Modules.Groups.Domain;
using MoveCircle.SharedKernel.Media;
using MoveCircle.SharedKernel.Groups;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Groups;

public static class GroupsModule
{
    public static IEndpointRouteBuilder MapGroupsModule(this IEndpointRouteBuilder endpoints)
    {
        var groups = endpoints.MapGroup("/api/v1/groups")
            .WithTags("Groups")
            .RequireAuthorization();

        groups.MapGet("/", ListGroupsAsync);
        groups.MapGet("/my", ListMyGroupsAsync);
        groups.MapGet("/{id:guid}", GetGroupByIdAsync);
        groups.MapGet("/{id:guid}/profile-image", GetGroupProfileImageAsync);
        groups.MapPost("/", CreateGroupAsync);
        groups.MapPut("/{id:guid}/profile-image", UploadGroupProfileImageAsync)
            .Accepts<IFormFile>("multipart/form-data")
            .DisableAntiforgery();
        groups.MapPost("/{id:guid}/join", JoinGroupAsync);
        groups.MapDelete("/{id:guid}/members/me", LeaveGroupAsync);
        groups.MapGet("/{id:guid}/members", ListMembersAsync);
        groups.MapGet("/{id:guid}/join-requests", ListPendingJoinRequestsAsync);
        groups.MapPost("/{id:guid}/join-requests/{userId:guid}/approve", ApproveJoinRequestAsync);
        groups.MapPost("/{id:guid}/join-requests/{userId:guid}/reject", RejectJoinRequestAsync);
        groups.MapPost("/{id:guid}/admins/{userId:guid}", AddAdminAsync);

        return endpoints;
    }

    private static async Task<IResult> ListGroupsAsync(
        GroupActivity? activity,
        IGroupRepository repository,
        CancellationToken cancellationToken)
    {
        var groups = await repository.ListAsync(activity, cancellationToken);
        return Results.Ok(groups.Select(group => group.ToResponse()));
    }

    private static async Task<IResult> ListMyGroupsAsync(
        ClaimsPrincipal user,
        IGroupRepository repository,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var groups = await repository.ListForUserAsync(userId, cancellationToken);
        return Results.Ok(groups.Select(group => group.ToResponse()));
    }

    private static async Task<IResult> GetGroupByIdAsync(
        Guid id,
        IGroupRepository repository,
        CancellationToken cancellationToken)
    {
        var group = await repository.GetByIdAsync(id, cancellationToken);
        return group is null ? Results.NotFound() : Results.Ok(group.ToResponse());
    }

    private static async Task<IResult> CreateGroupAsync(
        CreateGroupRequest request,
        ClaimsPrincipal user,
        IGroupRepository repository,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        try
        {
            var group = Group.Create(
                userId,
                request.Name,
                request.Description,
                request.Kind ?? GroupKind.Community,
                request.Activities,
                request.JoinPolicy,
                clock.UtcNow);

            await repository.AddAsync(group, cancellationToken);

            return Results.Created($"/api/v1/groups/{group.Id}", group.ToResponse());
        }
        catch (ArgumentException exception)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["group"] = [exception.Message]
            });
        }
    }

    private static async Task<IResult> UploadGroupProfileImageAsync(
        Guid id,
        IFormFile file,
        ClaimsPrincipal user,
        IGroupRepository repository,
        IGroupMembershipReader membershipReader,
        IGroupProfileImageService profileImageService,
        CancellationToken cancellationToken)
    {
        var authorizationProblem = await ValidateAdminAsync(
            id,
            user,
            repository,
            membershipReader,
            cancellationToken);

        if (authorizationProblem is not null)
        {
            return authorizationProblem;
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var details = await profileImageService.UploadAsync(
                id,
                file.FileName,
                file.ContentType,
                file.Length,
                stream,
                cancellationToken);

            return details is null
                ? Results.NotFound()
                : Results.Ok(new
                {
                    details.GroupId,
                    details.FileName,
                    details.ContentType,
                    details.Length,
                    details.UpdatedAtUtc,
                    Url = $"/api/v1/groups/{details.GroupId}/profile-image"
                });
        }
        catch (MediaValidationException exception)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [exception.Key] = exception.Errors.ToArray()
            });
        }
    }

    private static async Task<IResult> GetGroupProfileImageAsync(
        Guid id,
        IGroupProfileImageService profileImageService,
        CancellationToken cancellationToken)
    {
        var file = await profileImageService.GetAsync(id, cancellationToken);
        return file is null
            ? Results.NotFound()
            : Results.File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true);
    }

    private static async Task<IResult> JoinGroupAsync(
        Guid id,
        ClaimsPrincipal user,
        IGroupRepository repository,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await repository.RequestToJoinAsync(id, userId, clock.UtcNow, cancellationToken);

        return result switch
        {
            GroupJoinRequestResult.Joined => Results.Ok(new JoinGroupResponse(
                id,
                userId,
                GroupMembershipStatus.Active,
                "You have joined the group.")),
            GroupJoinRequestResult.PendingApproval => Results.Ok(new JoinGroupResponse(
                id,
                userId,
                GroupMembershipStatus.Pending,
                "Join request submitted for admin approval.")),
            GroupJoinRequestResult.NotFound => Results.NotFound(),
            GroupJoinRequestResult.AlreadyActiveMember => Results.Conflict(new { Message = "User is already an active member of this group." }),
            GroupJoinRequestResult.AlreadyPendingApproval => Results.Conflict(new { Message = "User already has a pending join request for this group." }),
            GroupJoinRequestResult.InviteOnly => Results.Problem(title: "This group is invite only.", statusCode: StatusCodes.Status403Forbidden),
            _ => Results.BadRequest()
        };
    }

    private static async Task<IResult> LeaveGroupAsync(
        Guid id,
        ClaimsPrincipal user,
        IGroupRepository repository,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await repository.LeaveAsync(id, userId, clock.UtcNow, cancellationToken);

        return result switch
        {
            GroupLeaveResult.Left => Results.NoContent(),
            GroupLeaveResult.PendingRequestCancelled => Results.NoContent(),
            GroupLeaveResult.NotFound => Results.NotFound(),
            GroupLeaveResult.NotMember => Results.Conflict(new { Message = "User is not an active or pending member of this group." }),
            GroupLeaveResult.LastAdmin => Results.Conflict(new { Message = "The last active admin cannot leave the group. Promote another admin first." }),
            _ => Results.BadRequest()
        };
    }

    private static async Task<IResult> ListMembersAsync(
        Guid id,
        IGroupRepository repository,
        CancellationToken cancellationToken)
    {
        if (!await repository.ExistsAsync(id, cancellationToken))
        {
            return Results.NotFound();
        }

        var members = await repository.ListMembersAsync(id, cancellationToken);
        return Results.Ok(members.Select(member => member.ToResponse()));
    }

    private static async Task<IResult> ListPendingJoinRequestsAsync(
        Guid id,
        ClaimsPrincipal user,
        IGroupRepository repository,
        IGroupMembershipReader membershipReader,
        CancellationToken cancellationToken)
    {
        var authorizationProblem = await ValidateAdminAsync(
            id,
            user,
            repository,
            membershipReader,
            cancellationToken);

        if (authorizationProblem is not null)
        {
            return authorizationProblem;
        }

        var members = await repository.ListPendingJoinRequestsAsync(id, cancellationToken);
        return Results.Ok(members.Select(member => member.ToResponse()));
    }

    private static async Task<IResult> ApproveJoinRequestAsync(
        Guid id,
        Guid userId,
        ClaimsPrincipal user,
        IGroupRepository repository,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var adminUserId))
        {
            return Results.Unauthorized();
        }

        var result = await repository.ApproveJoinRequestAsync(
            id,
            userId,
            adminUserId,
            clock.UtcNow,
            cancellationToken);

        return ToDecisionResult(result);
    }

    private static async Task<IResult> RejectJoinRequestAsync(
        Guid id,
        Guid userId,
        ClaimsPrincipal user,
        IGroupRepository repository,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var adminUserId))
        {
            return Results.Unauthorized();
        }

        var result = await repository.RejectJoinRequestAsync(
            id,
            userId,
            adminUserId,
            clock.UtcNow,
            cancellationToken);

        return ToDecisionResult(result);
    }

    private static async Task<IResult> AddAdminAsync(
        Guid id,
        Guid userId,
        ClaimsPrincipal user,
        IGroupRepository repository,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var adminUserId))
        {
            return Results.Unauthorized();
        }

        var result = await repository.AddAdminAsync(
            id,
            userId,
            adminUserId,
            clock.UtcNow,
            cancellationToken);

        return result switch
        {
            GroupAdminActionResult.Success => Results.NoContent(),
            GroupAdminActionResult.NotFound => Results.NotFound(),
            GroupAdminActionResult.Forbidden => Results.Forbid(),
            GroupAdminActionResult.MemberNotFound => Results.NotFound(),
            GroupAdminActionResult.AlreadyAdmin => Results.Conflict(new { Message = "User is already an admin of this group." }),
            _ => Results.BadRequest()
        };
    }

    private static async Task<IResult?> ValidateAdminAsync(
        Guid groupId,
        ClaimsPrincipal user,
        IGroupRepository repository,
        IGroupMembershipReader membershipReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        if (!await repository.ExistsAsync(groupId, cancellationToken))
        {
            return Results.NotFound();
        }

        if (!await membershipReader.IsAdminAsync(groupId, userId, cancellationToken))
        {
            return Results.Forbid();
        }

        return null;
    }

    private static IResult ToDecisionResult(GroupMembershipDecisionResult result)
    {
        return result switch
        {
            GroupMembershipDecisionResult.Success => Results.NoContent(),
            GroupMembershipDecisionResult.NotFound => Results.NotFound(),
            GroupMembershipDecisionResult.Forbidden => Results.Forbid(),
            GroupMembershipDecisionResult.RequestNotFound => Results.NotFound(),
            GroupMembershipDecisionResult.AlreadyActiveMember => Results.Conflict(new { Message = "User is already an active member of this group." }),
            _ => Results.BadRequest()
        };
    }

    private static bool TryGetCurrentUserId(ClaimsPrincipal user, out Guid userId)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }
}
