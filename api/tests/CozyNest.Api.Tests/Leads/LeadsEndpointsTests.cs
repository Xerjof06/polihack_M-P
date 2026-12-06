using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CozyNest.Api.Tests.Infrastructure;
using CozyNest.Application.Leads;
using CozyNest.Application.RealEstate;

namespace CozyNest.Api.Tests.Leads;

public sealed class LeadsEndpointsTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public LeadsEndpointsTests(ApiTestFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetLeadsReturnsSeededPreQualifiedLeadsOrderedDescending()
    {
        List<PreQualifiedLeadResponseDto>? leads = await _client.GetFromJsonAsync<List<PreQualifiedLeadResponseDto>>("/api/leads");

        Assert.NotNull(leads);
        Assert.True(leads.Count >= 3);
        Assert.Contains(leads, l => l.ClientName == "Alex Popescu" && l.MatchScore == 92);
        Assert.All(leads, lead =>
        {
            Assert.False(string.IsNullOrWhiteSpace(lead.AiSummary));
            Assert.NotEmpty(lead.KeyPreferences);
            Assert.NotEmpty(lead.ChatTranscript);
            Assert.InRange(lead.MatchScore, 0, 100);
        });

        for (int i = 1; i < leads.Count; i++)
        {
            Assert.True(leads[i - 1].CreatedAtUtc >= leads[i].CreatedAtUtc);
        }
    }

    [Fact]
    public async Task CreateLeadQualifiesTranscriptAppearsFirstAndSupportsStatusUpdates()
    {
        var createRequest = new CreateLeadRequestDto
        {
            PropertyId = "prop-cj-01",
            ClientName = "Maria Ionescu",
            ClientPhone = "+40 740 123 456",
            ClientEmail = "maria@example.com",
            PreferredMoveIn = "Din februarie",
            ClientNote = "Am un motan cuminte și lucrez remote.",
            ConsentToShareChat = true,
            ActiveFilters = new PropertyFilterQuery(
                Mode: "rent",
                MaxPrice: 650m,
                Rooms: 2,
                PetFriendly: true,
                CentralHeatingOnly: true,
                WorkFromHomeReady: true),
            ChatTranscript =
            [
                new LeadChatMessageDto("user", "Caut un apartament 2 camere în Gheorgheni până în 650 euro, pet-friendly."),
                new LeadChatMessageDto("assistant", "Am găsit apartamentul luminos de lângă Iulius Parc la 620 €."),
            ],
        };

        HttpResponseMessage createResponse = await _client.PostAsJsonAsync("/api/leads", createRequest);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        PreQualifiedLeadResponseDto? created = await createResponse.Content.ReadFromJsonAsync<PreQualifiedLeadResponseDto>();
        Assert.NotNull(created);
        Assert.Equal("Maria Ionescu", created.ClientName);
        Assert.Equal("prop-cj-01", created.PropertyId);
        Assert.Equal("new", created.Status);
        Assert.Equal(650m, created.BudgetMaxEur);
        Assert.Equal(2, created.DesiredRooms);
        Assert.InRange(created.MatchScore, 50, 100);
        Assert.Contains("Pet-friendly", created.KeyPreferences);
        Assert.Equal(2, created.ChatTranscript.Count);
        Assert.False(string.IsNullOrWhiteSpace(created.AiSummary));

        List<PreQualifiedLeadResponseDto>? allLeads = await _client.GetFromJsonAsync<List<PreQualifiedLeadResponseDto>>("/api/leads");
        Assert.NotNull(allLeads);
        Assert.Equal(created.Id, allLeads[0].Id);

        HttpResponseMessage patchResponse = await _client.PatchAsJsonAsync(
            $"/api/leads/{created.Id}/status",
            new UpdateLeadStatusRequestDto { Status = "scheduled" });
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);

        PreQualifiedLeadResponseDto? updated = await patchResponse.Content.ReadFromJsonAsync<PreQualifiedLeadResponseDto>();
        Assert.NotNull(updated);
        Assert.Equal("scheduled", updated.Status);
    }

    [Fact]
    public async Task CreateLeadRefusesMissingConsentContactOrPropertyWithProblemDetails()
    {
        HttpResponseMessage noConsent = await _client.PostAsJsonAsync("/api/leads", new CreateLeadRequestDto
        {
            PropertyId = "prop-cj-01",
            ClientName = "Test Client",
            ClientPhone = "+40 740 000 000",
            ConsentToShareChat = false,
            ChatTranscript = [],
        });
        await AssertProblemCodeAsync(noConsent, HttpStatusCode.UnprocessableEntity, "consent-required");

        HttpResponseMessage noContact = await _client.PostAsJsonAsync("/api/leads", new CreateLeadRequestDto
        {
            PropertyId = "prop-cj-01",
            ClientName = "Test Client",
            ConsentToShareChat = true,
            ChatTranscript = [],
        });
        await AssertProblemCodeAsync(noContact, HttpStatusCode.UnprocessableEntity, "contact-required");

        HttpResponseMessage missingProperty = await _client.PostAsJsonAsync("/api/leads", new CreateLeadRequestDto
        {
            PropertyId = "prop-missing-999",
            ClientName = "Test Client",
            ClientEmail = "client@example.com",
            ConsentToShareChat = true,
            ChatTranscript = [],
        });
        await AssertProblemCodeAsync(missingProperty, HttpStatusCode.UnprocessableEntity, "property-not-found");
    }

    [Fact]
    public async Task UpdateStatusRefusesInvalidStatusWithProblemDetails()
    {
        HttpResponseMessage invalidStatus = await _client.PatchAsJsonAsync(
            "/api/leads/lead-demo-01/status",
            new UpdateLeadStatusRequestDto { Status = "invalid_status" });

        await AssertProblemCodeAsync(invalidStatus, HttpStatusCode.UnprocessableEntity, "invalid-lead-status");
    }

    private static async Task AssertProblemCodeAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        string expectedCode)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using JsonDocument doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(expectedCode, doc.RootElement.GetProperty("code").GetString());
    }
}
