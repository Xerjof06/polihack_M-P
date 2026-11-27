using Bmw.Api.Errors;
using Bmw.Api.Observability;
using Bmw.Application;
using Bmw.Infrastructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Logging.AddApiLogging();

builder.Services.AddCors(options =>
{
    options.AddPolicy("BmwCors", policy =>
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

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseMiddleware<RequestCorrelationMiddleware>();
app.UseExceptionHandler(new ExceptionHandlerOptions { ExceptionHandler = _ => Task.CompletedTask });
app.UseRouting();
app.UseCors("BmwCors");
app.MapControllers();

app.Run();
