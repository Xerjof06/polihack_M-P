using Bmw.Domain.Diagnostics;

namespace Bmw.Domain.Tests.Diagnostics;

public sealed class KnowledgeBaseArticleTests
{
    [Fact]
    public void ConstructorRequiresAtLeastOneResolutionStep()
    {
        Assert.Throws<ArgumentException>(() =>
            new KnowledgeBaseArticle(
                "KB-1",
                "Test article",
                "REF-1",
                ["OS 9"],
                ["RO"],
                ["alexa"],
                "CAT",
                "Root cause",
                [],
                false));
    }

    [Fact]
    public void ConstructorCopiesCollectionsAndProperties()
    {
        var article = new KnowledgeBaseArticle(
            "KB-1",
            "Test article",
            "REF-1",
            ["OS 9"],
            ["RO"],
            ["alexa"],
            "CAT",
            "Root cause",
            ["Step 1"],
            true);

        Assert.Equal("KB-1", article.Id);
        Assert.Single(article.ResolutionSteps);
        Assert.True(article.RequiresDealerVisit);
    }
}
