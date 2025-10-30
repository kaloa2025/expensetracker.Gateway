using expenseTracker.Gateway.Extensions;
using expenseTracker.Gateway.Middleware;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

try
{
    Log.Information("Starting ExpenseTracker Gateway");

    // Add services to the container
    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();

    // Add custom services
    builder.Services.AddApplicationServices(builder.Configuration);
    builder.Services.AddHttpClients(builder.Configuration);
    builder.Services.AddJwtAuthentication(builder.Configuration);
    builder.Services.AddCorsConfiguration(builder.Configuration);
    builder.Services.AddSwaggerDocumentation();

    // Add health checks
    builder.Services.AddHealthChecks();

    var app = builder.Build();

    // Configure the HTTP request pipeline
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "ExpenseTracker Gateway API V1");
            c.RoutePrefix = string.Empty; // Set Swagger UI at root
        });
    }

    app.UseHttpsRedirection();

    // Add custom middleware
    app.UseMiddleware<RequestLoggingMiddleware>();
    app.UseMiddleware<ErrorHandlingMiddleware>();

    app.UseCors("DefaultCorsPolicy");

    app.UseAuthentication();
    app.UseMiddleware<JwtValidationMiddleware>();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHealthChecks("/health");

    Log.Information("ExpenseTracker Gateway started successfully");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "ExpenseTracker Gateway startup failed");
}
finally
{
    Log.CloseAndFlush();
}