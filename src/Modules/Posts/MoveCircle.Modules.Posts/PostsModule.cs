using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Posts.Application;
using MoveCircle.Modules.Posts.Domain;
using MoveCircle.Modules.Posts.Infrastructure.Persistence;
using MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;
using MoveCircle.SharedKernel.Events;
using MoveCircle.SharedKernel.Groups;
using MoveCircle.SharedKernel.Media;
using MoveCircle.SharedKernel.Time;
using MoveCircle.SharedKernel.Users;

namespace MoveCircle.Modules.Posts;

public static class PostsModule
{
    private const int MaxPostBodyLength = 2_000;
    private const int MaxCommentBodyLength = 2_000;
    private const int MaxMentionCount = 20;
    private const int MaxHashtagCount = 20;
    private const int MaxHashtagLength = 40;

    public static IEndpointRouteBuilder MapPostsModule(this IEndpointRouteBuilder endpoints)
    {
        var posts = endpoints.MapGroup("/api/v1/posts")
            .WithTags("Posts")
            .RequireAuthorization();

        posts.MapGet("/", ListPostsAsync);
        posts.MapGet("/{id:guid}", GetPostByIdAsync);
        posts.MapPost("/", CreatePostAsync);
        posts.MapGet("/{id:guid}/comments", ListCommentsAsync);
        posts.MapPost("/{id:guid}/comments", AddCommentAsync);
        posts.MapPut("/{id:guid}/reaction", UpsertReactionAsync);
        posts.MapDelete("/{id:guid}/reaction", DeleteReactionAsync);
        posts.MapGet("/{id:guid}/media", ListMediaAsync);
        posts.MapPost("/{id:guid}/media", UploadPostMediaAsync)
            .Accepts<IFormFile>("multipart/form-data")
            .DisableAntiforgery();
        posts.MapGet("/{id:guid}/media/{mediaId:guid}", GetMediaAsync);

        return endpoints;
    }

    private static async Task<IResult> ListPostsAsync(
        ClaimsPrincipal user,
        PostsDbContext dbContext,
        IUserFollowReader followReader,
        IGroupMembershipReader groupMembershipReader,
        IEventAccessReader eventAccessReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var followedAuthorIds = (await followReader.GetFollowingIdsAsync(userId, cancellationToken)).ToHashSet();
        var posts = await PostsWithDetails(dbContext)
            .AsNoTracking()
            .Where(post => !post.IsDeleted)
            .OrderByDescending(post => followedAuthorIds.Contains(post.AuthorId) || post.AuthorId == userId)
            .ThenByDescending(post => post.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var visiblePosts = new List<PostResponse>();
        foreach (var post in posts)
        {
            if (await CanViewPostAsync(
                post,
                userId,
                followReader,
                groupMembershipReader,
                eventAccessReader,
                cancellationToken,
                followedAuthorIds))
            {
                visiblePosts.Add(ToPostResponse(
                    post,
                    userId,
                    isFavoredInFeed: post.AuthorId == userId || followedAuthorIds.Contains(post.AuthorId)));
            }
        }

        return Results.Ok(visiblePosts);
    }

    private static async Task<IResult> GetPostByIdAsync(
        Guid id,
        ClaimsPrincipal user,
        PostsDbContext dbContext,
        IUserFollowReader followReader,
        IGroupMembershipReader groupMembershipReader,
        IEventAccessReader eventAccessReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var post = await PostsWithDetails(dbContext)
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == id && !candidate.IsDeleted, cancellationToken);

        if (post is null)
        {
            return Results.NotFound();
        }

        if (!await CanViewPostAsync(post, userId, followReader, groupMembershipReader, eventAccessReader, cancellationToken))
        {
            return Results.Forbid();
        }

        return Results.Ok(ToPostResponse(post, userId));
    }

    private static async Task<IResult> CreatePostAsync(
        CreatePostRequest request,
        ClaimsPrincipal user,
        PostsDbContext dbContext,
        IUserDirectoryReader userDirectoryReader,
        IGroupMembershipReader groupMembershipReader,
        IEventAccessReader eventAccessReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        if (!TryNormalizeText(request.Body, MaxPostBodyLength, "body", "Post body", out var body, out var validationProblem))
        {
            return validationProblem;
        }

        var visibility = request.Visibility ?? PostVisibility.Public;
        var targetProblem = await ValidatePostTargetAsync(
            visibility,
            request.GroupId,
            request.EventId,
            userId,
            groupMembershipReader,
            eventAccessReader,
            cancellationToken);

        if (targetProblem is not null)
        {
            return targetProblem;
        }

        var mentionsResult = await NormalizeMentionedUserIdsAsync(
            request.MentionedUserIds,
            userDirectoryReader,
            cancellationToken);

        if (mentionsResult.Problem is not null)
        {
            return mentionsResult.Problem;
        }

        var hashtagsResult = NormalizeHashtags(body, request.Hashtags);
        if (hashtagsResult.Problem is not null)
        {
            return hashtagsResult.Problem;
        }

        var now = clock.UtcNow;
        var post = new PostEntity
        {
            Id = Guid.CreateVersion7(),
            AuthorId = userId,
            Body = body,
            Visibility = visibility.ToString(),
            GroupId = request.GroupId,
            EventId = request.EventId,
            CreatedAtUtc = now,
            Mentions = mentionsResult.UserIds
                .Select(mentionedUserId => new PostMentionEntity
                {
                    MentionedUserId = mentionedUserId
                })
                .ToList(),
            Hashtags = hashtagsResult.Tags
                .Select(tag => new PostHashtagEntity
                {
                    Tag = tag
                })
                .ToList()
        };

        dbContext.Posts.Add(post);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/v1/posts/{post.Id}", ToPostResponse(post, userId, isFavoredInFeed: true));
    }

    private static async Task<IResult> ListCommentsAsync(
        Guid id,
        ClaimsPrincipal user,
        PostsDbContext dbContext,
        IUserFollowReader followReader,
        IGroupMembershipReader groupMembershipReader,
        IEventAccessReader eventAccessReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var post = await PostsWithDetails(dbContext)
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == id && !candidate.IsDeleted, cancellationToken);

        if (post is null)
        {
            return Results.NotFound();
        }

        if (!await CanViewPostAsync(post, userId, followReader, groupMembershipReader, eventAccessReader, cancellationToken))
        {
            return Results.Forbid();
        }

        var comments = await dbContext.PostComments
            .AsNoTracking()
            .Where(comment => comment.PostId == id && !comment.IsDeleted)
            .OrderBy(comment => comment.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return Results.Ok(comments.Select(ToCommentResponse));
    }

    private static async Task<IResult> AddCommentAsync(
        Guid id,
        CreatePostCommentRequest request,
        ClaimsPrincipal user,
        PostsDbContext dbContext,
        IUserFollowReader followReader,
        IUserDirectoryReader userDirectoryReader,
        IGroupMembershipReader groupMembershipReader,
        IEventAccessReader eventAccessReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        if (!TryNormalizeText(request.Body, MaxCommentBodyLength, "body", "Comment body", out var body, out var validationProblem))
        {
            return validationProblem;
        }

        var post = await PostsWithDetails(dbContext)
            .SingleOrDefaultAsync(candidate => candidate.Id == id && !candidate.IsDeleted, cancellationToken);

        if (post is null)
        {
            return Results.NotFound();
        }

        if (!await CanViewPostAsync(post, userId, followReader, groupMembershipReader, eventAccessReader, cancellationToken))
        {
            return Results.Forbid();
        }

        var mentionsResult = await NormalizeMentionedUserIdsAsync(
            request.MentionedUserIds,
            userDirectoryReader,
            cancellationToken);

        if (mentionsResult.Problem is not null)
        {
            return mentionsResult.Problem;
        }

        var comment = new PostCommentEntity
        {
            Id = Guid.CreateVersion7(),
            PostId = id,
            AuthorId = userId,
            Body = body,
            MentionedUserIdsJson = SerializeGuidCollection(mentionsResult.UserIds),
            CreatedAtUtc = clock.UtcNow
        };

        dbContext.PostComments.Add(comment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/v1/posts/{id}/comments/{comment.Id}", ToCommentResponse(comment));
    }

    private static async Task<IResult> UpsertReactionAsync(
        Guid id,
        UpsertPostReactionRequest request,
        ClaimsPrincipal user,
        PostsDbContext dbContext,
        IUserFollowReader followReader,
        IGroupMembershipReader groupMembershipReader,
        IEventAccessReader eventAccessReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        if (!Enum.IsDefined(request.ReactionType))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["reactionType"] = ["Reaction type is invalid."]
            });
        }

        var post = await PostsWithDetails(dbContext)
            .SingleOrDefaultAsync(candidate => candidate.Id == id && !candidate.IsDeleted, cancellationToken);

        if (post is null)
        {
            return Results.NotFound();
        }

        if (!await CanViewPostAsync(post, userId, followReader, groupMembershipReader, eventAccessReader, cancellationToken))
        {
            return Results.Forbid();
        }

        var now = clock.UtcNow;
        var reaction = await dbContext.PostReactions.SingleOrDefaultAsync(
            candidate => candidate.PostId == id && candidate.UserId == userId,
            cancellationToken);

        if (reaction is null)
        {
            reaction = new PostReactionEntity
            {
                PostId = id,
                UserId = userId,
                ReactionType = request.ReactionType.ToString(),
                CreatedAtUtc = now
            };
            dbContext.PostReactions.Add(reaction);
        }
        else
        {
            reaction.ReactionType = request.ReactionType.ToString();
            reaction.UpdatedAtUtc = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var updatedPost = await PostsWithDetails(dbContext)
            .AsNoTracking()
            .SingleAsync(candidate => candidate.Id == id, cancellationToken);

        return Results.Ok(ToPostResponse(updatedPost, userId));
    }

    private static async Task<IResult> DeleteReactionAsync(
        Guid id,
        ClaimsPrincipal user,
        PostsDbContext dbContext,
        IUserFollowReader followReader,
        IGroupMembershipReader groupMembershipReader,
        IEventAccessReader eventAccessReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var post = await PostsWithDetails(dbContext)
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == id && !candidate.IsDeleted, cancellationToken);

        if (post is null)
        {
            return Results.NotFound();
        }

        if (!await CanViewPostAsync(post, userId, followReader, groupMembershipReader, eventAccessReader, cancellationToken))
        {
            return Results.Forbid();
        }

        var reaction = await dbContext.PostReactions.SingleOrDefaultAsync(
            candidate => candidate.PostId == id && candidate.UserId == userId,
            cancellationToken);

        if (reaction is not null)
        {
            dbContext.PostReactions.Remove(reaction);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return Results.NoContent();
    }

    private static async Task<IResult> ListMediaAsync(
        Guid id,
        ClaimsPrincipal user,
        PostsDbContext dbContext,
        IUserFollowReader followReader,
        IGroupMembershipReader groupMembershipReader,
        IEventAccessReader eventAccessReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var post = await PostsWithDetails(dbContext)
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == id && !candidate.IsDeleted, cancellationToken);

        if (post is null)
        {
            return Results.NotFound();
        }

        if (!await CanViewPostAsync(post, userId, followReader, groupMembershipReader, eventAccessReader, cancellationToken))
        {
            return Results.Forbid();
        }

        return Results.Ok(post.Media.OrderByDescending(media => media.CreatedAtUtc).Select(ToMediaResponse));
    }

    private static async Task<IResult> UploadPostMediaAsync(
        Guid id,
        IFormFile file,
        ClaimsPrincipal user,
        PostsDbContext dbContext,
        IMediaStorage mediaStorage,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var post = await dbContext.Posts.SingleOrDefaultAsync(
            candidate => candidate.Id == id && !candidate.IsDeleted,
            cancellationToken);

        if (post is null)
        {
            return Results.NotFound();
        }

        if (post.AuthorId != userId)
        {
            return Results.Forbid();
        }

        try
        {
            MediaContentPolicy.ValidateLength(file.Length, MediaContentPolicy.MaxPostMediaBytes, "Post media");
            var extension = MediaContentPolicy.GetPostMediaExtension(file.ContentType);
            var mediaId = Guid.CreateVersion7();
            var blobName = MediaBlobName.PostMedia(id, mediaId, extension);
            var entity = new PostMediaEntity
            {
                Id = mediaId,
                PostId = id,
                BlobName = blobName,
                MediaType = MediaContentPolicy.GetPostMediaType(file.ContentType),
                FileName = NormalizeFileName(file.FileName, extension),
                ContentType = file.ContentType,
                Length = file.Length,
                CreatedByUserId = userId,
                CreatedAtUtc = clock.UtcNow
            };

            await using var stream = file.OpenReadStream();
            await mediaStorage.StoreAsync(blobName, stream, file.ContentType, cancellationToken);

            dbContext.PostMedia.Add(entity);
            await dbContext.SaveChangesAsync(cancellationToken);

            return Results.Created($"/api/v1/posts/{id}/media/{mediaId}", ToMediaResponse(entity));
        }
        catch (MediaValidationException exception)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [exception.Key] = exception.Errors.ToArray()
            });
        }
    }

    private static async Task<IResult> GetMediaAsync(
        Guid id,
        Guid mediaId,
        ClaimsPrincipal user,
        PostsDbContext dbContext,
        IMediaStorage mediaStorage,
        IUserFollowReader followReader,
        IGroupMembershipReader groupMembershipReader,
        IEventAccessReader eventAccessReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var post = await PostsWithDetails(dbContext)
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == id && !candidate.IsDeleted, cancellationToken);

        if (post is null)
        {
            return Results.NotFound();
        }

        if (!await CanViewPostAsync(post, userId, followReader, groupMembershipReader, eventAccessReader, cancellationToken))
        {
            return Results.Forbid();
        }

        var media = post.Media.SingleOrDefault(candidate => candidate.Id == mediaId);
        if (media is null)
        {
            return Results.NotFound();
        }

        var content = await mediaStorage.OpenReadAsync(media.BlobName, cancellationToken);
        return content is null
            ? Results.NotFound()
            : Results.File(content, media.ContentType, media.FileName, enableRangeProcessing: true);
    }

    private static async Task<IResult?> ValidatePostTargetAsync(
        PostVisibility visibility,
        Guid? groupId,
        Guid? eventId,
        Guid userId,
        IGroupMembershipReader groupMembershipReader,
        IEventAccessReader eventAccessReader,
        CancellationToken cancellationToken)
    {
        if (visibility is PostVisibility.Group && groupId is null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["groupId"] = ["Group id is required for group posts."]
            });
        }

        if (visibility is PostVisibility.Event && eventId is null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["eventId"] = ["Event id is required for event posts."]
            });
        }

        if (visibility is not PostVisibility.Group && groupId is not null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["groupId"] = ["Group id can only be set for group posts."]
            });
        }

        if (visibility is not PostVisibility.Event && eventId is not null)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["eventId"] = ["Event id can only be set for event posts."]
            });
        }

        if (visibility is PostVisibility.Group &&
            !await groupMembershipReader.IsActiveMemberAsync(groupId!.Value, userId, cancellationToken))
        {
            return Results.Forbid();
        }

        if (visibility is PostVisibility.Event &&
            !await eventAccessReader.CanViewEventScopedContentAsync(eventId!.Value, userId, cancellationToken))
        {
            return Results.Forbid();
        }

        return null;
    }

    private static async Task<bool> CanViewPostAsync(
        PostEntity post,
        Guid userId,
        IUserFollowReader followReader,
        IGroupMembershipReader groupMembershipReader,
        IEventAccessReader eventAccessReader,
        CancellationToken cancellationToken,
        IReadOnlySet<Guid>? followedAuthorIds = null)
    {
        if (post.AuthorId == userId)
        {
            return true;
        }

        var visibility = ParseVisibility(post.Visibility);
        return visibility switch
        {
            PostVisibility.Public => true,
            PostVisibility.Followers => followedAuthorIds?.Contains(post.AuthorId)
                ?? await followReader.IsFollowingAsync(userId, post.AuthorId, cancellationToken),
            PostVisibility.Group => post.GroupId is not null &&
                await groupMembershipReader.IsActiveMemberAsync(post.GroupId.Value, userId, cancellationToken),
            PostVisibility.Event => post.EventId is not null &&
                await eventAccessReader.CanViewEventScopedContentAsync(post.EventId.Value, userId, cancellationToken),
            _ => false
        };
    }

    private static IQueryable<PostEntity> PostsWithDetails(PostsDbContext dbContext)
    {
        return dbContext.Posts
            .AsSplitQuery()
            .Include(post => post.Comments)
            .Include(post => post.Reactions)
            .Include(post => post.Media)
            .Include(post => post.Mentions)
            .Include(post => post.Hashtags);
    }

    private static PostResponse ToPostResponse(
        PostEntity post,
        Guid currentUserId,
        bool isFavoredInFeed = false)
    {
        var reactionCounts = post.Reactions
            .GroupBy(reaction => ParseReactionType(reaction.ReactionType))
            .Select(group => new PostReactionCountResponse(group.Key, group.Count()))
            .OrderBy(count => count.ReactionType)
            .ToArray();
        var currentUserReaction = post.Reactions.SingleOrDefault(reaction => reaction.UserId == currentUserId);

        return new PostResponse(
            post.Id,
            post.AuthorId,
            post.Body,
            ParseVisibility(post.Visibility),
            post.GroupId,
            post.EventId,
            post.CreatedAtUtc,
            post.UpdatedAtUtc,
            post.IsDeleted,
            isFavoredInFeed,
            post.Hashtags.Select(hashtag => hashtag.Tag).Order().ToArray(),
            post.Mentions.Select(mention => mention.MentionedUserId).Order().ToArray(),
            post.Media.OrderByDescending(media => media.CreatedAtUtc).Select(ToMediaResponse).ToArray(),
            new PostEngagementSummaryResponse(
                post.Comments.Count(comment => !comment.IsDeleted),
                post.Reactions.Count,
                reactionCounts),
            currentUserReaction is null ? null : ParseReactionType(currentUserReaction.ReactionType));
    }

    private static PostCommentResponse ToCommentResponse(PostCommentEntity comment)
    {
        return new PostCommentResponse(
            comment.Id,
            comment.PostId,
            comment.AuthorId,
            comment.Body,
            DeserializeGuidCollection(comment.MentionedUserIdsJson),
            comment.CreatedAtUtc,
            comment.UpdatedAtUtc);
    }

    private static PostMediaResponse ToMediaResponse(PostMediaEntity media)
    {
        return new PostMediaResponse(
            media.Id,
            media.PostId,
            media.MediaType,
            media.FileName,
            media.ContentType,
            media.Length,
            media.CreatedByUserId,
            media.CreatedAtUtc,
            $"/api/v1/posts/{media.PostId}/media/{media.Id}");
    }

    private static async Task<(IReadOnlyCollection<Guid> UserIds, IResult? Problem)> NormalizeMentionedUserIdsAsync(
        IReadOnlyCollection<Guid>? mentionedUserIds,
        IUserDirectoryReader userDirectoryReader,
        CancellationToken cancellationToken)
    {
        if (mentionedUserIds is null || mentionedUserIds.Count == 0)
        {
            return ([], null);
        }

        var distinctIds = mentionedUserIds
            .Where(userId => userId != Guid.Empty)
            .Distinct()
            .Take(MaxMentionCount + 1)
            .ToArray();

        if (distinctIds.Length > MaxMentionCount)
        {
            return ([], Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["mentionedUserIds"] = [$"A post can mention at most {MaxMentionCount} users."]
            }));
        }

        foreach (var mentionedUserId in distinctIds)
        {
            if (!await userDirectoryReader.ExistsAsync(mentionedUserId, cancellationToken))
            {
                return ([], Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["mentionedUserIds"] = [$"Mentioned user '{mentionedUserId}' does not exist."]
                }));
            }
        }

        return (distinctIds, null);
    }

    private static (IReadOnlyCollection<string> Tags, IResult? Problem) NormalizeHashtags(
        string body,
        IReadOnlyCollection<string>? explicitHashtags)
    {
        var tags = ExtractHashtags(body).ToList();

        if (explicitHashtags is not null)
        {
            foreach (var hashtag in explicitHashtags)
            {
                var normalized = NormalizeHashtag(hashtag);
                if (normalized is null)
                {
                    continue;
                }

                tags.Add(normalized);
            }
        }

        var distinctTags = tags
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .Take(MaxHashtagCount + 1)
            .ToArray();

        if (distinctTags.Length > MaxHashtagCount)
        {
            return ([], Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["hashtags"] = [$"A post can contain at most {MaxHashtagCount} hashtags."]
            }));
        }

        return (distinctTags, null);
    }

    private static IEnumerable<string> ExtractHashtags(string body)
    {
        for (var index = 0; index < body.Length; index++)
        {
            if (body[index] != '#')
            {
                continue;
            }

            var start = index + 1;
            var end = start;
            while (end < body.Length && IsHashtagCharacter(body[end]))
            {
                end++;
            }

            if (end > start)
            {
                var tag = NormalizeHashtag(body[start..end]);
                if (tag is not null)
                {
                    yield return tag;
                }
            }

            index = end;
        }
    }

    private static string? NormalizeHashtag(string? hashtag)
    {
        hashtag = hashtag?.Trim().TrimStart('#').ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(hashtag))
        {
            return null;
        }

        if (hashtag.Length > MaxHashtagLength || !hashtag.All(IsHashtagCharacter))
        {
            return null;
        }

        return hashtag;
    }

    private static bool IsHashtagCharacter(char value)
    {
        return char.IsLetterOrDigit(value) || value is '_' or '-';
    }

    private static bool TryNormalizeText(
        string? value,
        int maxLength,
        string key,
        string label,
        out string normalized,
        out IResult validationProblem)
    {
        normalized = value?.Trim() ?? string.Empty;
        validationProblem = Results.Empty;

        if (string.IsNullOrWhiteSpace(normalized))
        {
            validationProblem = Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [key] = [$"{label} is required."]
            });
            return false;
        }

        if (normalized.Length > maxLength)
        {
            validationProblem = Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [key] = [$"{label} cannot exceed {maxLength} characters."]
            });
            return false;
        }

        return true;
    }

    private static string? SerializeGuidCollection(IReadOnlyCollection<Guid> values)
    {
        return values.Count == 0 ? null : JsonSerializer.Serialize(values);
    }

    private static IReadOnlyCollection<Guid> DeserializeGuidCollection(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<IReadOnlyCollection<Guid>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static PostVisibility ParseVisibility(string visibility)
    {
        return Enum.TryParse<PostVisibility>(visibility, out var parsed)
            ? parsed
            : PostVisibility.Public;
    }

    private static PostReactionType ParseReactionType(string reactionType)
    {
        return Enum.TryParse<PostReactionType>(reactionType, out var parsed)
            ? parsed
            : PostReactionType.Like;
    }

    private static string NormalizeFileName(string fileName, string extension)
    {
        fileName = Path.GetFileName(fileName);
        return string.IsNullOrWhiteSpace(fileName) ? $"post-media{extension}" : fileName;
    }

    private static bool TryGetCurrentUserId(ClaimsPrincipal user, out Guid userId)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }
}
