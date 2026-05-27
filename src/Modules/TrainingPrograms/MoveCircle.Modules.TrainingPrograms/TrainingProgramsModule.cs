using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.TrainingPrograms.Application;
using MoveCircle.Modules.TrainingPrograms.Domain;
using MoveCircle.Modules.TrainingPrograms.Infrastructure.Persistence;
using MoveCircle.Modules.TrainingPrograms.Infrastructure.Persistence.Entities;
using MoveCircle.SharedKernel.Groups;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.TrainingPrograms;

public static class TrainingProgramsModule
{
    public static IEndpointRouteBuilder MapTrainingProgramsModule(this IEndpointRouteBuilder endpoints)
    {
        var programs = endpoints.MapGroup("/api/v1/training-programs")
            .WithTags("Training Programs")
            .RequireAuthorization();

        programs.MapGet("/", ListProgramsAsync);
        programs.MapGet("/{id:guid}", GetProgramAsync);
        programs.MapGet("/{id:guid}/join-requests", ListJoinRequestsAsync);
        programs.MapPost("/", CreateProgramAsync);
        programs.MapPost("/{id:guid}/join", JoinProgramAsync);
        programs.MapPost("/{id:guid}/join-requests/{userId:guid}/approve", ApproveJoinRequestAsync);
        programs.MapPost("/{id:guid}/join-requests/{userId:guid}/reject", RejectJoinRequestAsync);

        return endpoints;
    }

    private static async Task<IResult> ListProgramsAsync(
        TrainingProgramsDbContext dbContext,
        CancellationToken cancellationToken,
        TrainingActivity? activity = null)
    {
        var query = dbContext.TrainingPrograms
            .AsNoTracking()
            .Where(program => !program.IsCancelled);

        if (activity is not null)
        {
            var activityName = activity.Value.ToString();
            query = query.Where(program => program.Activity == activityName);
        }

        var programs = await query
            .Include(program => program.Members)
            .OrderBy(program => program.StartsAtUtc)
            .ToListAsync(cancellationToken);

        return Results.Ok(programs.Select(ToResponse));
    }

    private static async Task<IResult> GetProgramAsync(
        Guid id,
        TrainingProgramsDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var program = await dbContext.TrainingPrograms
            .AsNoTracking()
            .Include(candidate => candidate.Members)
            .SingleOrDefaultAsync(candidate => candidate.Id == id && !candidate.IsCancelled, cancellationToken);

        return program is null ? Results.NotFound() : Results.Ok(ToResponse(program));
    }

    private static async Task<IResult> CreateProgramAsync(
        CreateTrainingProgramRequest request,
        ClaimsPrincipal user,
        TrainingProgramsDbContext dbContext,
        IGroupMembershipReader groupMembershipReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var errors = Validate(request);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["trainingProgram"] = errors.ToArray()
            });
        }

        if (request.Visibility is TrainingProgramVisibility.Group &&
            request.GroupId is Guid groupId &&
            !await groupMembershipReader.IsAdminAsync(groupId, userId, cancellationToken))
        {
            return Results.Forbid();
        }

        var now = clock.UtcNow;
        var program = new TrainingProgramEntity
        {
            Id = Guid.CreateVersion7(),
            Title = request.Title.Trim(),
            Description = Normalize(request.Description),
            Activity = request.Activity.ToString(),
            Visibility = request.Visibility.ToString(),
            GroupId = request.GroupId,
            GoalRaceName = Normalize(request.GoalRaceName),
            GoalRaceDate = request.GoalRaceDate,
            StartsAtUtc = request.StartsAtUtc,
            EndsAtUtc = request.EndsAtUtc,
            Capacity = request.Capacity,
            WeeklySchedule = Normalize(request.WeeklySchedule),
            CreatedByUserId = userId,
            CreatedAtUtc = now,
            Members =
            [
                new TrainingProgramMemberEntity
                {
                    ProgramId = Guid.Empty,
                    UserId = userId,
                    Status = TrainingProgramMemberStatus.Active.ToString(),
                    RequestedAtUtc = now,
                    JoinedAtUtc = now
                }
            ]
        };

        program.Members.Single().ProgramId = program.Id;
        dbContext.TrainingPrograms.Add(program);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/v1/training-programs/{program.Id}", ToResponse(program));
    }

    private static async Task<IResult> JoinProgramAsync(
        Guid id,
        ClaimsPrincipal user,
        TrainingProgramsDbContext dbContext,
        IGroupMembershipReader groupMembershipReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var program = await dbContext.TrainingPrograms
            .Include(candidate => candidate.Members)
            .SingleOrDefaultAsync(candidate => candidate.Id == id && !candidate.IsCancelled, cancellationToken);

        if (program is null)
        {
            return Results.NotFound();
        }

        if (program.Visibility == TrainingProgramVisibility.Group.ToString() &&
            program.GroupId is Guid groupId &&
            !await groupMembershipReader.IsActiveMemberAsync(groupId, userId, cancellationToken))
        {
            return Results.Forbid();
        }

        var existing = program.Members.SingleOrDefault(member => member.UserId == userId);
        if (existing?.Status == TrainingProgramMemberStatus.Active.ToString())
        {
            return Results.Conflict(new { Message = "User is already in this training program." });
        }

        if (existing?.Status == TrainingProgramMemberStatus.Pending.ToString())
        {
            return Results.Conflict(new { Message = "User already has a pending request for this training program." });
        }

        var activeCount = program.Members.Count(member => member.Status == TrainingProgramMemberStatus.Active.ToString());
        var status = program.Visibility == TrainingProgramVisibility.Private.ToString()
            ? TrainingProgramMemberStatus.Pending
            : TrainingProgramMemberStatus.Active;

        if (status is TrainingProgramMemberStatus.Active && program.Capacity is not null && activeCount >= program.Capacity.Value)
        {
            return Results.Conflict(new { Message = "Training program capacity has been reached." });
        }

        var now = clock.UtcNow;
        if (existing is null)
        {
            program.Members.Add(new TrainingProgramMemberEntity
            {
                ProgramId = id,
                UserId = userId,
                Status = status.ToString(),
                RequestedAtUtc = now,
                JoinedAtUtc = status is TrainingProgramMemberStatus.Active ? now : null
            });
        }
        else
        {
            existing.Status = status.ToString();
            existing.RequestedAtUtc = now;
            existing.JoinedAtUtc = status is TrainingProgramMemberStatus.Active ? now : null;
            existing.RespondedAtUtc = null;
            existing.RespondedByUserId = null;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(new TrainingProgramJoinResponse(
            id,
            userId,
            status,
            status is TrainingProgramMemberStatus.Pending
                ? "Join request submitted for approval."
                : "You have joined the training program."));
    }

    private static async Task<IResult> ListJoinRequestsAsync(
        Guid id,
        ClaimsPrincipal user,
        TrainingProgramsDbContext dbContext,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        var auth = await ValidateManagerAsync(id, user, dbContext, groupMembershipReader, cancellationToken);
        if (auth is not null)
        {
            return auth;
        }

        var pending = TrainingProgramMemberStatus.Pending.ToString();
        var members = await dbContext.TrainingProgramMembers
            .AsNoTracking()
            .Where(member => member.ProgramId == id && member.Status == pending)
            .OrderBy(member => member.RequestedAtUtc)
            .ToListAsync(cancellationToken);

        return Results.Ok(members.Select(ToMemberResponse));
    }

    private static Task<IResult> ApproveJoinRequestAsync(
        Guid id,
        Guid userId,
        ClaimsPrincipal user,
        TrainingProgramsDbContext dbContext,
        IGroupMembershipReader groupMembershipReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        return DecideJoinRequestAsync(id, userId, user, TrainingProgramMemberStatus.Active, dbContext, groupMembershipReader, clock, cancellationToken);
    }

    private static Task<IResult> RejectJoinRequestAsync(
        Guid id,
        Guid userId,
        ClaimsPrincipal user,
        TrainingProgramsDbContext dbContext,
        IGroupMembershipReader groupMembershipReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        return DecideJoinRequestAsync(id, userId, user, TrainingProgramMemberStatus.Rejected, dbContext, groupMembershipReader, clock, cancellationToken);
    }

    private static async Task<IResult> DecideJoinRequestAsync(
        Guid id,
        Guid userId,
        ClaimsPrincipal user,
        TrainingProgramMemberStatus decision,
        TrainingProgramsDbContext dbContext,
        IGroupMembershipReader groupMembershipReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var auth = await ValidateManagerAsync(id, user, dbContext, groupMembershipReader, cancellationToken);
        if (auth is not null)
        {
            return auth;
        }

        var member = await dbContext.TrainingProgramMembers.SingleOrDefaultAsync(
            candidate => candidate.ProgramId == id && candidate.UserId == userId,
            cancellationToken);

        if (member?.Status != TrainingProgramMemberStatus.Pending.ToString())
        {
            return Results.NotFound();
        }

        var now = clock.UtcNow;
        member.Status = decision.ToString();
        member.JoinedAtUtc = decision is TrainingProgramMemberStatus.Active ? now : null;
        member.RespondedAtUtc = now;
        member.RespondedByUserId = actorUserId;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult?> ValidateManagerAsync(
        Guid programId,
        ClaimsPrincipal user,
        TrainingProgramsDbContext dbContext,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var program = await dbContext.TrainingPrograms
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == programId && !candidate.IsCancelled, cancellationToken);

        if (program is null)
        {
            return Results.NotFound();
        }

        if (program.CreatedByUserId == userId ||
            (program.GroupId is Guid groupId && await groupMembershipReader.IsAdminAsync(groupId, userId, cancellationToken)))
        {
            return null;
        }

        return Results.Forbid();
    }

    private static TrainingProgramResponse ToResponse(TrainingProgramEntity entity)
    {
        return new TrainingProgramResponse(
            entity.Id,
            entity.Title,
            entity.Description,
            Enum.Parse<TrainingActivity>(entity.Activity),
            Enum.Parse<TrainingProgramVisibility>(entity.Visibility),
            entity.GroupId,
            entity.GoalRaceName,
            entity.GoalRaceDate,
            entity.StartsAtUtc,
            entity.EndsAtUtc,
            entity.Capacity,
            entity.Members.Count(member => member.Status == TrainingProgramMemberStatus.Active.ToString()),
            entity.WeeklySchedule,
            entity.CreatedByUserId,
            entity.CreatedAtUtc,
            entity.IsCancelled);
    }

    private static TrainingProgramMemberResponse ToMemberResponse(TrainingProgramMemberEntity entity)
    {
        return new TrainingProgramMemberResponse(
            entity.ProgramId,
            entity.UserId,
            Enum.Parse<TrainingProgramMemberStatus>(entity.Status),
            entity.RequestedAtUtc,
            entity.JoinedAtUtc,
            entity.RespondedAtUtc,
            entity.RespondedByUserId);
    }

    private static List<string> Validate(CreateTrainingProgramRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Length > 160)
        {
            errors.Add("Title is required and cannot exceed 160 characters.");
        }

        if (!Enum.IsDefined(request.Activity))
        {
            errors.Add("Activity is invalid.");
        }

        if (!Enum.IsDefined(request.Visibility))
        {
            errors.Add("Visibility is invalid.");
        }

        if (request.Visibility is TrainingProgramVisibility.Group && request.GroupId is null)
        {
            errors.Add("Group training programs require a group id.");
        }

        if (request.StartsAtUtc >= request.EndsAtUtc)
        {
            errors.Add("Start time must be before end time.");
        }

        if (request.Capacity is <= 0)
        {
            errors.Add("Capacity must be greater than zero when supplied.");
        }

        return errors;
    }

    private static string? Normalize(string? value)
    {
        value = value?.Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static bool TryGetCurrentUserId(ClaimsPrincipal user, out Guid userId)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }
}
