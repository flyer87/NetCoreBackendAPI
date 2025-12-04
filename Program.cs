using System.Collections.Concurrent;
using System.Collections.Generic;
using UserManagementAPI;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();
builder.Services.AddSingleton<RequestLoggingMiddleware>();
builder.Services.AddSingleton<ErrorHandlingMiddleware>();
builder.Services.AddSingleton<AuthenticationMiddleware>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Error handling middleware (MUST BE FIRST)
app.UseMiddleware<ErrorHandlingMiddleware>();

// Authentication middleware (BEFORE other middleware)
app.UseMiddleware<AuthenticationMiddleware>();

// Custom logging middleware
app.UseMiddleware<RequestLoggingMiddleware>();

var users = new ConcurrentDictionary<int, User>
{
    [1] = new User(1, "Alice Johnson", "alice.johnson@example.com"),
    [2] = new User(2, "Bob Smith", "bob.smith@example.com")
};

var nextId = users.Keys.Max() + 1;

// Create - Remove try-catch, let middleware handle exceptions
app.MapPost("/users", (User user) =>
{
    if (string.IsNullOrWhiteSpace(user.Name))
        return Results.BadRequest(new { error = "Name is required and cannot be empty." });
    
    if (string.IsNullOrWhiteSpace(user.Email))
        return Results.BadRequest(new { error = "Email is required and cannot be empty." });
    
    if (!IsValidEmail(user.Email))
        return Results.BadRequest(new { error = "Invalid email format." });
    
    var newUser = new User(Interlocked.Increment(ref nextId), user.Name, user.Email);
    users[newUser.Id] = newUser;
    return Results.Created($"/users/{newUser.Id}", newUser);
});

// Root
app.MapGet("/", () => Results.Ok("Hello from root!"));

// Read all - Remove try-catch
app.MapGet("/users", () => Results.Ok(users.Values));

// Read by Id - Remove try-catch
app.MapGet("/users/{id}", (int id) =>
{
    return users.TryGetValue(id, out var user)
        ? Results.Ok(user)
        : Results.NotFound(new { error = $"User with ID {id} not found." });
});

// Update - Remove try-catch
app.MapPut("/users/{id}", (int id, User updatedUser) =>
{
    if (!users.TryGetValue(id, out _)) 
        return Results.NotFound(new { error = $"User with ID {id} not found." });
    
    if (string.IsNullOrWhiteSpace(updatedUser.Name))
        return Results.BadRequest(new { error = "Name is required and cannot be empty." });
    
    if (string.IsNullOrWhiteSpace(updatedUser.Email))
        return Results.BadRequest(new { error = "Email is required and cannot be empty." });
    
    if (!IsValidEmail(updatedUser.Email))
        return Results.BadRequest(new { error = "Invalid email format." });

    var newUser = updatedUser with { Id = id };
    users[id] = newUser;
    return Results.Ok(newUser);
});

// Delete - Remove try-catch
app.MapDelete("/users/{id}", (int id) =>
{
    //throw new Exception("Yumers excpetion");
    return users.Remove(id, out _)
        ? Results.NoContent()
        : Results.NotFound(new { error = $"User with ID {id} not found." });
});

app.Run();

static bool IsValidEmail(string email)
{
    if (string.IsNullOrWhiteSpace(email)) return false;
    
    try
    {
        var addr = new System.Net.Mail.MailAddress(email);
        return addr.Address == email;
    }
    catch
    {
        return false;
    }
}