using DialDen.RLS.Abstractions.Languages;

namespace DialDen.RLS.Abstractions.Applications;

public interface IReviewApplicationLanguage
{
    Task<bool> Review(int postingId, int applicationId, SupportedLanguage language, LanguageSkill skill,
        ReviewLanguageRequest request, CancellationToken cancellationToken);
}