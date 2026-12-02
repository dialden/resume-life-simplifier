namespace DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;

public sealed record ExtractedLanguage(
    string Language, string? Proficiency, string? Skill = null, string? OriginalProficiency = null);
