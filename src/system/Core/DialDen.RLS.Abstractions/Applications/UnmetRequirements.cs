using DialDen.RLS.Abstractions.Postings;

namespace DialDen.RLS.Abstractions.Applications;

/// <summary>Requirements currently assessed as unmet for an application.</summary>
public sealed record UnmetRequirements(string? Education, IReadOnlyList<LanguageRequirement> Languages);