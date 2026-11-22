
using Borrowly.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Register Infrastructure services
builder.Services.AddInfrastructure(builder.Configuration);

// Register API services
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure HTTP pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
