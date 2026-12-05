namespace CozyNest.Domain.RealEstate;

public sealed class Neighborhood
{
    private Neighborhood()
    {
        Id = string.Empty;
        Name = string.Empty;
        City = string.Empty;
        UpcomingProjects = [];
    }

    public Neighborhood(
        string id,
        string name,
        string city,
        decimal avgRentPerSqm,
        decimal avgBuyPerSqm,
        int developmentPotentialScore,
        int quietnessScore,
        int transitScore,
        IReadOnlyList<string> upcomingProjects)
    {
        Validate(
            id,
            name,
            city,
            avgRentPerSqm,
            avgBuyPerSqm,
            developmentPotentialScore,
            quietnessScore,
            transitScore,
            upcomingProjects);

        Id = id;
        Name = name;
        City = city;
        AvgRentPerSqm = avgRentPerSqm;
        AvgBuyPerSqm = avgBuyPerSqm;
        DevelopmentPotentialScore = developmentPotentialScore;
        QuietnessScore = quietnessScore;
        TransitScore = transitScore;
        UpcomingProjects = upcomingProjects;
    }

    public string Id { get; private set; }

    public string Name { get; private set; }

    public string City { get; private set; }

    public decimal AvgRentPerSqm { get; private set; }

    public decimal AvgBuyPerSqm { get; private set; }

    public int DevelopmentPotentialScore { get; private set; }

    public int QuietnessScore { get; private set; }

    public int TransitScore { get; private set; }

    public IReadOnlyList<string> UpcomingProjects { get; private set; }

    private static void Validate(
        string id,
        string name,
        string city,
        decimal avgRentPerSqm,
        decimal avgBuyPerSqm,
        int developmentPotentialScore,
        int quietnessScore,
        int transitScore,
        IReadOnlyList<string> upcomingProjects)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        ArgumentNullException.ThrowIfNull(upcomingProjects);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(avgRentPerSqm);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(avgBuyPerSqm);

        ValidateScore(developmentPotentialScore, nameof(developmentPotentialScore));
        ValidateScore(quietnessScore, nameof(quietnessScore));
        ValidateScore(transitScore, nameof(transitScore));
    }

    private static void ValidateScore(int score, string paramName)
    {
        if (score is < 1 or > 10)
        {
            throw new ArgumentOutOfRangeException(paramName);
        }
    }
}
