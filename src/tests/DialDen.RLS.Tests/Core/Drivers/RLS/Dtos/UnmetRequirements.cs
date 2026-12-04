namespace DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;

public sealed record UnmetRequirements(string? Education, IReadOnlyList<UnmetLanguageRequirement> Languages);