using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var app = builder.Build();


app.UseCors();


var tasks = new ConcurrentDictionary<long, TaskItem>();


app.MapGet("/api/tasks", () =>
{
    return Results.Ok(tasks.Values);
});


app.MapPost("/api/tasks", async (HttpContext context) =>
{
    var newTask = await context.Request.ReadFromJsonAsync<TaskItemRequest>();
    if (newTask is null || string.IsNullOrWhiteSpace(newTask.Description))
        return Results.BadRequest("Invalid task");

    var task = new TaskItem(
        Id: DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        Description: newTask.Description,
        Completed: newTask.Completed
    );

    tasks[task.Id] = task;
    return Results.Ok(task);
});


app.MapPut("/api/tasks/{id:long}", async (long id, HttpContext context) =>
{
    if (!tasks.ContainsKey(id))
        return Results.NotFound();

    var update = await context.Request.ReadFromJsonAsync<TaskItemRequest>();
    if (update is null)
        return Results.BadRequest();

    var updated = new TaskItem(id, update.Description, update.Completed);
    tasks[id] = updated;
    return Results.Ok(updated);
});


app.MapDelete("/api/tasks/{id:long}", (long id) =>
{
    if (tasks.TryRemove(id, out _))
        return Results.NoContent();

    return Results.NotFound();
});

app.Run();


record TaskItem(long Id, string Description, bool Completed);
record TaskItemRequest(string Description, bool Completed);
