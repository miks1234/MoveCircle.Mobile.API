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
        users.MapGet("/me/profile-image", GetMyProfileImageAsync);
        users.MapGet("/{id:guid}/profile-image", GetProfileImageAsync);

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

    private static async Task<IResult> ExecuteAsync<TResponse>(Func<Task<TResponse>> action)
    {
        try
        {
            return Results.Ok(await action());
        }
        catch (UserAccountException exception) when (exception.StatusCode == StatusCodes.Status400BadRequest)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [exception.ErrorKey] = exception.Errors.ToArray()
            });
        }
        catch (UserAccountException exception)
        {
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

    private static bool TryGetCurrentUserId(ClaimsPrincipal user, out Guid userId)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }
}
