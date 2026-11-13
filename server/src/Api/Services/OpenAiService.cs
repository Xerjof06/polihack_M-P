using System.Text.Json;
using Api.Models;
using OpenAI.Chat;

namespace Api.Services;

public class OpenAiService : IAiService
{
    private readonly string _apiKey;
    private readonly string _model;
    private readonly ILogger<OpenAiService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public OpenAiService(IConfiguration config, ILogger<OpenAiService> logger)
    {
        _apiKey = config["OpenAI:ApiKey"] ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? "";
        _model = config["OpenAI:Model"] ?? "gpt-4o-mini";
        _logger = logger;
    }

    public async Task<AiAnalysisResponse> AnalyzeScenarioAsync(AiAnalysisRequest request, CancellationToken ct = default)
    {
        // Daca nu este setata cheia inca, intoarcem direct Fallback-ul determinist
        if (string.IsNullOrWhiteSpace(_apiKey) || _apiKey == "PUNE_CHEIA_OPENAI_AICI")
        {
            _logger.LogWarning("OpenAI API Key nu este configurata. Se returneaza raspunsul de Fallback.");
            return BuildFallbackResponse(request);
        }

        try
        {
            var client = new ChatClient(_model, _apiKey);

            string systemPrompt = """
                Esti un copilot AI inteligent dezvoltat pentru ecosistemul BMW TechWorks.
                Analizeaza datele primite si raspunde STRICT in format JSON valid (fara markdown ```json),
                respectand exact urmatoarea structura:
                {
                  "isFallback": false,
                  "summary": "Explicatie clara si concisa in limba romana (max 2 fraze)",
                  "riskOrEfficiencyLevel": "OPTIMAL | WARNING | CRITICAL",
                  "recommendedActions": [
                    { "title": "Titlu scurt", "description": "Detalii actiune", "priority": "HIGH | MEDIUM | LOW" }
                  ],
                  "mapPoints": [
                    { "label": "Nume Punct", "lat": 46.7712, "lng": 23.6236, "category": "STATION | ALERT | DESTINATION" }
                  ]
                }
                """;

            string contextJson = JsonSerializer.Serialize(request, JsonOptions);

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(systemPrompt),
                new UserChatMessage($"Analizeaza urmatorul context: {contextJson}")
            };

            ChatCompletion completion = await client.CompleteChatAsync(messages, cancellationToken: ct);
            string rawJson = completion.Content[0].Text.Trim();

            // Curatare de siguranta daca LLM-ul pune blocuri markdown
            if (rawJson.StartsWith("```"))
            {
                rawJson = rawJson.Replace("```json", "").Replace("```", "").Trim();
            }

            var parsed = JsonSerializer.Deserialize<AiAnalysisResponse>(rawJson, JsonOptions);
            return parsed ?? BuildFallbackResponse(request);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Eroare la apelul AI. Se comuta automat pe Fallback pentru a proteja Demo-ul.");
            return BuildFallbackResponse(request);
        }
    }

    private static AiAnalysisResponse BuildFallbackResponse(AiAnalysisRequest request)
    {
        return new AiAnalysisResponse(
            IsFallback: true,
            Summary: $"[Mod Demo / Fallback] Analiza completa pentru scenariul '{request.ScenarioName}'. Parametrii au fost optimizati local.",
            RiskOrEfficiencyLevel: "OPTIMAL",
            RecommendedActions:
            [
                new AiActionItem(
                    "Optimizare Traseu & Energie",
                    "Oprire recomandata la statia ultra-fast Ionity (150 kW) timp de 18 minute.",
                    "HIGH"
                ),
                new AiActionItem(
                    "Pre-conditionare Baterie",
                    "Activare automata incalzire baterie cu 15 km inainte de punctul de incarcare.",
                    "MEDIUM"
                )
            ],
            MapPoints:
            [
                new MapPointDto("Start: Cluj-Napoca (BMW TechWorks)", 46.7712, 23.6236, "START"),
                new MapPointDto("Statie Ionity Turda (350 kW)", 46.5667, 23.7833, "STATION"),
                new MapPointDto("Destinatie: Sibiu Hub", 45.7983, 24.1256, "DESTINATION")
            ]
        );
    }
}
