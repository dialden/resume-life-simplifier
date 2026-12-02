using DialDen.RLS.Abstractions.Languages;

namespace DialDen.RLS.JobApplications;

public sealed record ResumeLanguageInformation(string Language, string? Proficiency, LanguageSkill? Skill);
