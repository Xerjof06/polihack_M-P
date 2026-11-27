using Bmw.Domain.Diagnostics;

namespace Bmw.Application.Diagnostics;

public interface IKnowledgeBaseProvider
{
    IReadOnlyList<KnowledgeBaseArticle> GetArticles();
}
