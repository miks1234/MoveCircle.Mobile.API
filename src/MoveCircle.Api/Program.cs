using Microsoft.OpenApi;
using MoveCircle.Infrastructure.Media;
using MoveCircle.Infrastructure.SqlServer;
using MoveCircle.Modules.Advertising;
using MoveCircle.Modules.Advertising.Infrastructure;
using MoveCircle.Modules.Events;
using MoveCircle.Modules.Events.Infrastructure;
using MoveCircle.Modules.Groups;
using MoveCircle.Modules.Groups.Infrastructure;
using MoveCircle.Modules.Messaging;
using MoveCircle.Modules.Messaging.Infrastructure;
using MoveCircle.Modules.Notifications;
using MoveCircle.Modules.Notifications.Infrastructure;
using MoveCircle.Modules.Posts;
using MoveCircle.Modules.Posts.Infrastructure;
using MoveCircle.Modules.Safety;
using MoveCircle.Modules.Safety.Infrastructure;
using MoveCircle.Modules.TrainingPrograms;
using MoveCircle.Modules.TrainingPrograms.Infrastructure;
using MoveCircle.Modules.Users;
using MoveCircle.Modules.Users.Infrastructure.Authentication;
using MoveCircle.Modules.Users.Infrastructure;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var defaultConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "MoveCircle Mobile API",
        Version = "v1",
        Description = "Local testing surface for the MoveCircle modular monolith API."
    });
    options.AddSecurityDefinition(UserSessionAuthenticationDefaults.AuthenticationScheme, new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "Opaque",
        Description = "Paste the sessionToken returned by POST /api/v1/users/sign-in."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference(UserSessionAuthenticationDefaults.AuthenticationScheme, document)] = []
    });
});
builder.Services.AddProblemDetails();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var partitionKey = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? context.Connection.RemoteIpAddress?.ToString()
            ?? "anonymous";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 120,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});
builder.Services.AddMediaInfrastructure(builder.Configuration);
builder.Services.AddSqlServerInfrastructure(builder.Configuration);
builder.Services.AddPostsModule(defaultConnectionString);
builder.Services.AddEventsModule(defaultConnectionString);
builder.Services.AddGroupsModule(defaultConnectionString);
builder.Services.AddMessagingModule(defaultConnectionString);
builder.Services.AddAdvertisingModule(defaultConnectionString);
builder.Services.AddTrainingProgramsModule(defaultConnectionString);
builder.Services.AddSafetyModule(defaultConnectionString);
builder.Services.AddNotificationsModule(defaultConnectionString);
builder.Services.AddUsersModule(defaultConnectionString, builder.Configuration);

var app = builder.Build();

if (app.Configuration.GetValue("Database:AutoInitialize", true))
{
    await app.Services.InitializeSqlServerDatabaseAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.DocumentTitle = "MoveCircle Mobile API";
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MoveCircle Mobile API v1");
    });
}
else
{
    app.UseExceptionHandler();
}

app.UseStatusCodePages();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapGet("/", () => Results.Redirect("/health"));
app.MapGet("/docs", () => Results.Redirect("/swagger"));
app.MapGet("/health", () => Results.Ok(new
{
    Status = "Healthy",
    Service = "MoveCircle Mobile API"
}));

app.MapPostsModule();
app.MapEventsModule();
app.MapGroupsModule();
app.MapMessagingModule();
app.MapAdvertisingModule();
app.MapTrainingProgramsModule();
app.MapSafetyModule();
app.MapNotificationsModule();
app.MapUsersModule();

app.Run();
