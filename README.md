# WebAPI.FireForgetRepository

Example ASP.NET Core 8 project demonstrating the correct pattern for executing repository/database context commands on background threads using the "Fire and Forget" pattern.

## The Problem

In ASP.NET Core, `DbContext` and repositories are typically registered with a **scoped lifetime**. This means they are tied to the HTTP request lifecycle. When you try to use them on a background thread after the request completes, you'll encounter `ObjectDisposedException` errors.

## The Solution

This project demonstrates three approaches to handling fire-and-forget database operations:

### 1. Incorrect Approach (`UpdateBlogFastIncorrectly`)
```csharp
// DON'T DO THIS - the scoped DbContext may be disposed
_ = Task.Run(async () => {
    await _repository.AuditBlogUpdate(audit); // Will likely fail!
});
```

### 2. Messy Approach (`UpdateBlogFastMessy`)
```csharp
// Works but pollutes controller with DI infrastructure
_ = Task.Run(async () => {
    using var scope = serviceScopeFactory.CreateScope();
    var repository = scope.ServiceProvider.GetRequiredService<IRepository>();
    await repository.AuditBlogUpdate(audit);
});
```

### 3. Correct Approach (`UpdateBlogFast`)
```csharp
// Clean - encapsulates scope management in a dedicated handler
_fireForgetRepositoryHandler.Execute(async (repository, ct) => {
    await repository.AuditBlogUpdate(audit, ct);
});
```

## Project Structure

```
├── Controllers/
│   └── BlogController.cs          # API endpoints demonstrating all approaches
├── Database/
│   ├── BloggingContext.cs         # EF Core DbContext
│   ├── Repository.cs              # Repository implementation
│   ├── FireForgetRepositoryHandler.cs  # The fire-and-forget pattern implementation
│   └── Interfaces/
│       ├── IRepository.cs
│       └── IFireForgetRepositoryHandler.cs
├── Model/
│   ├── Blog.cs
│   └── BlogAudit.cs
└── Program.cs                     # Application entry point with DI configuration
```

## Key Features

- **.NET 8** with minimal hosting model
- **Proper logging** with `ILogger<T>` instead of `Console.WriteLine`
- **Graceful shutdown** via `IHostApplicationLifetime.ApplicationStopping`
- **CancellationToken support** for cooperative cancellation
- **Input validation** with Data Annotations
- **Swagger/OpenAPI** documentation

## Running the Project

```bash
dotnet restore
dotnet run
```

Navigate to `https://localhost:5001/swagger` to see the API documentation.

## API Endpoints

| Endpoint | Method | Description |
|----------|--------|-------------|
| `/Blog/UpdateBlog` | POST | Synchronous update + audit (slowest, safest) |
| `/Blog/UpdateBlogFast` | POST | Fire-and-forget with proper scope handling |
| `/Blog/UpdateBlogFastMessy` | POST | Fire-and-forget with inline scope creation |
| `/Blog/UpdateBlogFastIncorrectly` | POST | Demonstrates the wrong approach |

## The FireForgetRepositoryHandler

The key component is `FireForgetRepositoryHandler` which:

1. Creates a new DI scope for each background operation
2. Resolves a fresh repository instance within that scope
3. Handles exceptions with proper logging
4. Supports cancellation via `IHostApplicationLifetime`

```csharp
public void Execute(Func<IRepository, CancellationToken, Task> databaseWork)
{
    var cancellationToken = _applicationLifetime.ApplicationStopping;

    _ = Task.Run(async () =>
    {
        try
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IRepository>();
            await databaseWork(repository, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing fire-and-forget database operation");
        }
    }, cancellationToken);
}
```

## License

MIT
