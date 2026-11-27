using Bmw.Domain.Diagnostics;

namespace Bmw.Application.Diagnostics;

public interface IBmwMcpToolbox
{
    CarDataVehicleProfile? FindVehicleCarData(string vehicleId);

    CarDataVehicleProfile GetVehicleCarData(string vehicleId);

    KnowledgeBaseArticle SearchReleaseNotesAndFaq(string symptom, string osVersion, string country);

    RegionalBackendStatus CheckBackendAndRegionalStatus(string country, string originMarket);

    DealerTicketItem GenerateDealerTicket(string vehicleId, string diagnosisSummary);
}
