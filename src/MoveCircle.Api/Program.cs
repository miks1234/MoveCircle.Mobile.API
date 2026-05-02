using Microsoft.OpenApi;
using MoveCircle.Infrastructure.SqlServer;
using MoveCircle.Modules.Events;
using MoveCircle.Modules.Events.Infrastructure;
using MoveCircle.Modules.Notifications;
using MoveCircle.Modules.Posts;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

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
});
builder.Services.AddProblemDetails();
builder.Services.AddSqlServerInfrastructure(builder.Configuration);
builder.Services.AddPostsModule();
builder.Services.AddEventsModule(builder.Configuration.GetConnectionString("Default"));
builder.Services.AddNotificationsModule();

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

app.MapGet("/", () => Results.Redirect("/health"));
app.MapGet("/docs", () => Results.Redirect("/swagger"));
app.MapGet("/health", () => Results.Ok(new
{
    Status = "Healthy",
    Service = "MoveCircle Mobile API"
}));

app.MapPostsModule();
app.MapEventsModule();
app.MapNotificationsModule();

app.Run();
