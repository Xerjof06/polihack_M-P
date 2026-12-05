using CozyNest.Api.Errors;
using CozyNest.Api.Observability;
using CozyNest.Application;
using CozyNest.Infrastructure;
using CozyNest.Infrastructure.Persistence;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Logging.AddApiLogging();

builder.Services.AddCors(options =>
{
    options.AddPolicy("CozyNestCors", policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders(ObservabilityFields.CorrelationIdHeader, "ETag");
    });
});

builder.Services.AddControllers();
builder.Services.AddApiErrorResponses();
builder.Services.AddOpenApi();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

WebApplication app = builder.Build();

await CozyNestDbSeeder.InitializeAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseMiddleware<RequestCorrelationMiddleware>();
app.UseExceptionHandler(new ExceptionHandlerOptions { ExceptionHandler = _ => Task.CompletedTask });
app.UseStaticFiles();
app.UseRouting();
app.UseCors("CozyNestCors");
app.MapControllers();

app.Run();
