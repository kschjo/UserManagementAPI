using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

public static class UsersApi
{
    public static RouteGroupBuilder MapUsersApi(this IEndpointRouteBuilder app)
    {
        var users = new List<User>
        {
            new(1, "Alice", "alice@example.com"),
            new(2, "Bob", "bob@example.com")
        };

        var nextId = users.Max(u => u.Id) + 1;

        var usersApi = app.MapGroup("/users");

        usersApi.MapGet("/", () => users.ToArray())
            .WithName("GetUsers");

        usersApi.MapGet("/{id:int}", (int id) =>
        {
            if (id <= 0)
            {
                return Results.BadRequest("Id must be greater than 0.");
            }

            return users.FirstOrDefault(u => u.Id == id) is { } user
                ? Results.Ok(user)
                : Results.NotFound();
        })
            .WithName("GetUserById");

        usersApi.MapPost("/", (CreateUserRequest request, [FromServices] IValidator<CreateUserRequest> validator) =>
        {
            var validationResult = validator.Validate(request);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(ToValidationErrors(validationResult));
            }

            var user = new User(nextId++, request.Name, request.Email);
            users.Add(user);

            return Results.Created($"/users/{user.Id}", user);
        }).WithName("CreateUser");

        usersApi.MapPut("/{id:int}", (int id, UpdateUserRequest request, [FromServices] IValidator<UpdateUserRequest> validator) =>
        {
            if (id <= 0)
            {
                return Results.BadRequest("Id must be greater than 0.");
            }

            var validationResult = validator.Validate(request);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(ToValidationErrors(validationResult));
            }

            var existing = users.FirstOrDefault(u => u.Id == id);
            if (existing is null)
            {
                return Results.NotFound();
            }

            var updated = existing with { Name = request.Name, Email = request.Email };
            var index = users.FindIndex(u => u.Id == id);
            users[index] = updated;

            return Results.Ok(updated);
        }).WithName("UpdateUser");

        usersApi.MapDelete("/{id:int}", (int id) =>
        {
            if (id <= 0)
            {
                return Results.BadRequest("Id must be greater than 0.");
            }

            var removed = users.RemoveAll(u => u.Id == id);
            return removed > 0 ? Results.NoContent() : Results.NotFound();
        }).WithName("DeleteUser");

        return usersApi;
    }

    private static Dictionary<string, string[]> ToValidationErrors(ValidationResult validationResult)
    {
        return validationResult.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage).Distinct().ToArray());
    }
}

public record User(int Id, string Name, string Email);
public record CreateUserRequest(string Name, string Email);
public record UpdateUserRequest(string Name, string Email);

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(255);
    }
}

public sealed class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(255);
    }
}
