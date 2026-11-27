namespace Bmw.Application.Diagnostics;

public sealed record DealerTicketItem(
    string TicketId,
    string VinModel,
    string RootCauseCategory,
    string TechnicalPayload);
