namespace CozyNest.Application.Agent;

public sealed record InlinePropertyCardItem(
    string Id,
    string Title,
    string NeighborhoodName,
    int Sqm,
    int Floor,
    string Highlight,
    string Mode,
    string Image,
    decimal Price,
    int Rooms);

