namespace DialDen.RLS.Abstractions.Applications;

/// <summary>A recruiter's verdict and note for a language requirement.</summary>
public sealed record ReviewLanguageRequest(bool? OverrideMet, string? Note, int Version);