using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MoveCircle.Modules.Users.Application;
using MoveCircle.SharedKernel.Media;

namespace MoveCircle.Modules.Users;

public static class UsersModule
{
    public static IEndpointRouteBuilder MapUsersModule(this IEndpointRouteBuilder endpoints)
    {
        var publicUsers = endpoints.MapGroup("/api/v1/users")
            .WithTags("Users")
            .AllowAnonymous();

        publicUsers.MapPost("/sign-up", SignUpAsync);
        publicUsers.MapPost("/set-password", SetPasswordAsync);
        publicUsers.MapPost("/sign-in", SignInAsync);
        publicUsers.MapPost("/password-reset/request", RequestPasswordResetAsync);
        publicUsers.MapPost("/password-reset/confirm", ConfirmPasswordResetAsync);
        publicUsers.MapPost("/email-confirmation/request", RequestEmailConfirmationAsync);
        publicUsers.MapPost("/email-confirmation/confirm", ConfirmEmailAsync);

        var users = endpoints.MapGroup("/api/v1/users")
            .WithTags("Users")
            .RequireAuthorization();

        users.MapPut("/me/profile-image", UploadMyProfileImageAsync)
            .Accepts<IFormFile>("multipart/form-data")
            .DisableAntiforgery();
        users.MapGet("/me/profile", GetMyProfileAsync);
        users.MapPut("/me/profile", UpdateMyProfileAsync);
        users.MapGet("/me/profile-image", GetMyProfileImageAsync);
        users.MapGet("/me/followers", ListMyFollowersAsync);
        users.MapGet("/me/following", ListMyFollowingAsync);
        users.MapPost("/me/following/{followedUserId:guid}", FollowAsync);
        users.MapDelete("/me/following/{followedUserId:guid}", UnfollowAsync);
        users.MapGet("/me/relationship", GetMyRelationshipSummaryAsync);
        users.MapGet("/{id:guid}/profile", GetProfileAsync);
        users.MapGet("/{id:guid}/profile-image", GetProfileImageAsync);
        users.MapGet("/{id:guid}/followers", ListFollowersAsync);
        users.MapGet("/{id:guid}/following", ListFollowingAsync);
        users.MapGet("/{id:guid}/relationship", GetRelationshipSummaryAsync);
        users.MapGet("/me/sessions", ListMySessionsAsync);
        users.MapDelete("/me/sessions/current", RevokeCurrentSessionAsync);
        users.MapDelete("/me/sessions/{sessionId:guid}", RevokeSessionAsync);
        users.MapPost("/me/sessions/revoke-others", RevokeOtherSessionsAsync);

        return endpoints;
    }

    private static async Task<IResult> SignUpAsync(
        SignUpRequest request,
        IUserAccountService service,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => service.SignUpAsync(request, cancellationToken));
    }

    private static async Task<IResult> SetPasswordAsync(
        SetPasswordRequest request,
        IUserAccountService service,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => service.SetPasswordAsync(request, cancellationToken));
    }

    private static async Task<IResult> SignInAsync(
        SignInRequest request,
        IUserAccountService service,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => service.SignInAsync(request, cancellationToken));
    }

    private static async Task<IResult> RequestPasswordResetAsync(
        RequestPasswordResetRequest request,
        IUserAccountService service,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => service.RequestPasswordResetAsync(request, cancellationToken));
    }

    private static async Task<IResult> ConfirmPasswordResetAsync(
        ConfirmPasswordResetRequest request,
        IUserAccountService service,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => service.ConfirmPasswordResetAsync(request, cancellationToken));
    }

    private static async Task<IResult> RequestEmailConfirmationAsync(
        RequestEmailConfirmationRequest request,
        IUserAccountService service,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(() => service.RequestEmailConfirmationAsync(request, cancellationToken));
    }

    private static async Task<IResult> ConfirmEmailAsync(
        ConfirmEmailRequest request,
        IUserAccountService service,
        CancellationToken cancellationToken)
    {
            return await ExecuteAsync(() => service.ConfirmEmailAsync(request, cancellationToken));
    }

    private static async Task<IResult> GetMyProfileAsync(
        ClaimsPrincipal user,
        IUserProfileDetailsService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var profile = await service.GetAsync(userId, userId, cancellationToken);
        return profile is null ? Results.NotFound() : Results.Ok(profile);
    }

    private static async Task<IResult> UpdateMyProfileAsync(
        UpdateUserProfileRequest request,
        ClaimsPrincipal user,
        IUserProfileDetailsService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        try
        {
            var profile = await service.UpdateAsync(userId, request, cancellationToken);
            return profile is null ? Results.NotFound() : Results.Ok(profile);
        }
        catch (UserAccountException exception)
        {
            return ToUserAccountProblem(exception);
        }
    }

    private static async Task<IResult> GetProfileAsync(
        Guid id,
        ClaimsPrincipal user,
        IUserProfileDetailsService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var profile = await service.GetAsync(userId, id, cancellationToken);
        return profile is null ? Results.NotFound() : Results.Ok(profile);
    }

    private static async Task<IResult> UploadMyProfileImageAsync(
        IFormFile file,
        ClaimsPrincipal user,
        IUserProfileImageService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var details = await service.UploadAsync(
                userId,
                file.FileName,
                file.ContentType,
                file.Length,
                stream,
                cancellationToken);

            return details is null
                ? Results.NotFound()
                : Results.Ok(new
                {
                    details.UserId,
                    details.FileName,
                    details.ContentType,
                    details.Length,
                    details.UpdatedAtUtc,
                    Url = $"/api/v1/users/{details.UserId}/profile-image"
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

    private static async Task<IResult> GetMyProfileImageAsync(
        ClaimsPrincipal user,
        IUserProfileImageService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        return await GetProfileImageAsync(userId, service, cancellationToken);
    }

    private static async Task<IResult> GetProfileImageAsync(
        Guid id,
        IUserProfileImageService service,
        CancellationToken cancellationToken)
    {
        var file = await service.GetAsync(id, cancellationToken);
        return file is null
            ? Results.NotFound()
            : Results.File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true);
    }

    private static async Task<IResult> FollowAsync(
        Guid followedUserId,
        ClaimsPrincipal user,
        IUserFollowService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await service.FollowAsync(userId, followedUserId, cancellationToken);
        return result.Status switch
        {
            UserFollowActionStatus.Followed => Results.Created($"/api/v1/users/me/following/{followedUserId}", result),
            UserFollowActionStatus.AlreadyFollowing => Results.Ok(result),
            UserFollowActionStatus.NotFound => Results.NotFound(),
            UserFollowActionStatus.CannotFollowSelf => SelfFollowValidationProblem(),
            _ => Results.Ok(result)
        };
    }

    private static async Task<IResult> UnfollowAsync(
        Guid followedUserId,
        ClaimsPrincipal user,
        IUserFollowService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await service.UnfollowAsync(userId, followedUserId, cancellationToken);
        return result.Status switch
        {
            UserFollowActionStatus.NotFound => Results.NotFound(),
            UserFollowActionStatus.CannotFollowSelf => SelfFollowValidationProblem(),
            _ => Results.NoContent()
        };
    }

    private static async Task<IResult> ListMyFollowersAsync(
        ClaimsPrincipal user,
        IUserFollowService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        return await ListFollowersAsync(userId, service, cancellationToken);
    }

    private static async Task<IResult> ListMyFollowingAsync(
        ClaimsPrincipal user,
        IUserFollowService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        return await ListFollowingAsync(userId, service, cancellationToken);
    }

    private static async Task<IResult> GetMyRelationshipSummaryAsync(
        ClaimsPrincipal user,
        IUserFollowService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        return await GetRelationshipSummaryAsync(userId, user, service, cancellationToken);
    }

    private static async Task<IResult> ListFollowersAsync(
        Guid id,
        IUserFollowService service,
        CancellationToken cancellationToken)
    {
        var followers = await service.ListFollowersAsync(id, cancellationToken);
        return followers is null ? Results.NotFound() : Results.Ok(followers);
    }

    private static async Task<IResult> ListFollowingAsync(
        Guid id,
        IUserFollowService service,
        CancellationToken cancellationToken)
    {
        var following = await service.ListFollowingAsync(id, cancellationToken);
        return following is null ? Results.NotFound() : Results.Ok(following);
    }

    private static async Task<IResult> GetRelationshipSummaryAsync(
        Guid id,
        ClaimsPrincipal user,
        IUserFollowService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var summary = await service.GetSummaryAsync(userId, id, cancellationToken);
        return summary is null ? Results.NotFound() : Results.Ok(summary);
    }

    private static async Task<IResult> ListMySessionsAsync(
        ClaimsPrincipal user,
        IUserSessionService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        _ = TryGetCurrentSessionId(user, out var currentSessionId);
        return Results.Ok(await service.ListAsync(userId, currentSessionId, cancellationToken));
    }

    private static async Task<IResult> RevokeCurrentSessionAsync(
        ClaimsPrincipal user,
        IUserSessionService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId) ||
            !TryGetCurrentSessionId(user, out var sessionId))
        {
            return Results.Unauthorized();
        }

        var revoked = await service.RevokeAsync(userId, sessionId, cancellationToken);
        return revoked ? Results.NoContent() : Results.NotFound();
    }

    private static async Task<IResult> RevokeSessionAsync(
        Guid sessionId,
        ClaimsPrincipal user,
        IUserSessionService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var revoked = await service.RevokeAsync(userId, sessionId, cancellationToken);
        return revoked ? Results.NoContent() : Results.NotFound();
    }

    private static async Task<IResult> RevokeOtherSessionsAsync(
        ClaimsPrincipal user,
        IUserSessionService service,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId) ||
            !TryGetCurrentSessionId(user, out var sessionId))
        {
            return Results.Unauthorized();
        }

        var count = await service.RevokeOthersAsync(userId, sessionId, cancellationToken);
        return Results.Ok(new { RevokedCount = count });
    }

    private static async Task<IResult> ExecuteAsync<TResponse>(Func<Task<TResponse>> action)
    {
        try
        {
            return Results.Ok(await action());
        }
        catch (UserAccountException exception)
        {
            return ToUserAccountProblem(exception);
        }
    }

    private static bool TryGetCurrentUserId(ClaimsPrincipal user, out Guid userId)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }

    private static bool TryGetCurrentSessionId(ClaimsPrincipal user, out Guid sessionId)
    {
        var value = user.FindFirstValue("session_id");
        return Guid.TryParse(value, out sessionId);
    }

    private static IResult SelfFollowValidationProblem()
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["followedUserId"] = ["A user cannot follow themselves."]
        });
    }

    private static IResult ToUserAccountProblem(UserAccountException exception)
    {
        if (exception.StatusCode == StatusCodes.Status400BadRequest)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [exception.ErrorKey] = exception.Errors.ToArray()
            });
        }

        return Results.Problem(
            title: exception.Message,
            statusCode: exception.StatusCode,
            extensions: new Dictionary<string, object?>
            {
                ["errors"] = new Dictionary<string, string[]>
                {
                    [exception.ErrorKey] = exception.Errors.ToArray()
                }
            });
    }
}
