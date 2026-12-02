namespace DialDen.RLS.JobSites;

public sealed record JobSiteLanguageRequirements(
    JobSiteLanguageProficiency? FrenchSpeaking = null,
    JobSiteLanguageProficiency? FrenchWriting = null,
    JobSiteLanguageProficiency? EnglishSpeaking = null,
    JobSiteLanguageProficiency? EnglishWriting = null);
