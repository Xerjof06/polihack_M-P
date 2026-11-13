using Api.Endpoints;
using Api.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. CORS complet deschis pentru dezvoltare locala cu Angular (localhost:4200)
builder.Services.AddCors(options =>
{
    options.AddPolicy("HackathonCors", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// 2. Swagger / OpenAPI pentru testare rapida fara frontend
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 3. Servicii aplicatie (HttpClient pentru OSRM/API-uri externe + AI Service)
builder.Services.AddHttpClient();
builder.Services.AddSingleton<IAiService, OpenAiService>();

var app = builder.Build();

app.UseCors("HackathonCors");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 4. Inregistrare Endpoint-uri
app.MapHealthEndpoints();
app.MapAiEndpoints();

app.Run();

// Necesar pentru WebApplicationFactory in teste automate (Smoke & Contract Tests)
public partial class Program { }

