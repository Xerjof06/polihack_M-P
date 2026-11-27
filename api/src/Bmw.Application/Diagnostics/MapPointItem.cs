namespace Bmw.Application.Diagnostics;

public sealed record MapPointItem(
    string Label,
    double Lat,
    double Lng,
    string Category);
