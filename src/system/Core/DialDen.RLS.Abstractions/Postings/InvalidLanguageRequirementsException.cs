namespace DialDen.RLS.Abstractions.Postings;

public sealed class InvalidLanguageRequirementsException()
    : Exception("Language requirements must contain unique, supported language and skill pairs.");
