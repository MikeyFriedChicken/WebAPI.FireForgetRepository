using Microsoft.EntityFrameworkCore;
using MikeyFriedChicken.WebAPI.FireForgetRepository.Database;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();

// Configure DbContext with in-memory database
builder.Services.AddDbContext<BloggingContext>(options =>
    options.UseInMemoryDatabase("BloggingDatabase"));

// Repository should be Scoped to align with DbContext lifetime
builder.Services.AddScoped<IRepository, Repository>();

// Fire-and-forget handler is Singleton as it manages its own scopes
builder.Services.AddSingleton<IFireForgetRepositoryHandler, FireForgetRepositoryHandler>();

// Add OpenAPI/Swagger documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApiDocument(config =>
{
    config.PostProcess = document =>
    {
        document.Info.Version = "v1";
        document.Info.Title = "Fire and Forget Repository";
        document.Info.Description = "Example project demonstrating correct patterns for running database commands on background threads in ASP.NET Core";
        document.Info.Contact = new NSwag.OpenApiContact
        {
            Name = "Michael",
            Email = string.Empty,
        };
        document.Info.License = new NSwag.OpenApiLicense
        {
            Name = "MIT",
        };
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseRouting();
app.UseAuthorization();
app.MapControllers();

// Enable Swagger UI
app.UseOpenApi();
app.UseSwaggerUi();
app.UseReDoc();

app.Run();
