using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MoveCircle.Modules.Users.Application;

namespace MoveCircle.Modules.Users;

public static class UsersModule
{
    public static IEndpointRouteBuilder MapUsersModule(this IEndpointRouteBuilder endpoints)
    {
        var users = endpoints.MapGroup("/api/v1/users")
            .WithTags("Users")
            .AllowAnonymous();

        users.MapPost("/sign-up", SignUpAsync);
        users.MapPost("/set-password", SetPasswordAsync);
        users.MapPost("/sign-in", SignInAsync);
        users.MapPost("/password-reset/request", RequestPasswordResetAsync);
        users.MapPost("/password-reset/confirm", ConfirmPasswordResetAsync);
        users.MapPost("/email-confirmation/request", RequestEmailConfirmationAsync);
        users.MapPost("/email-confirmation/confirm", ConfirmEmailAsync);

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
}
