using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using DialDen.RLS.Tests.Core.Dsl.UseCases;

namespace DialDen.RLS.Tests.Core.Dsl.Scenario.When;

public class WhenCreatePosting : BaseWhen<CreatePostingResponse, CreatePostingVerification>
{
    private string _title = "Software Engineer";
    private string _description = "Build and maintain software for our customers.";
    private LanguageRequirements? _languageRequirements;

    public WhenCreatePosting WithLanguageRequirement(string language, string skill, string proficiency)
    {
        _languageRequirements = (_languageRequirements ?? new()).With(language, skill, proficiency);
        return this;
    }

    public WhenCreatePosting WithoutLanguageRequirement(string language, string skill)
    {
        _languageRequirements = (_languageRequirements ?? new()).Without(language, skill);
        return this;
    }

    public WhenCreatePosting WithLanguageRequirements(
        string? frenchSpeaking = null, string? frenchWriting = null,
        string? englishSpeaking = null, string? englishWriting = null)
    {
        _languageRequirements = new(frenchSpeaking, frenchWriting, englishSpeaking, englishWriting);
        return this;
    }

    public WhenCreatePosting WithDescription(string description)
    {
        _description = description;
        return this;
    }

    internal WhenCreatePosting(UseCaseDsl app, ScenarioDsl scenario, Func<Task> setup)
        : base(app, scenario, setup)
    {
    }

    public WhenCreatePosting WithTitle(string title)
    {
        _title = title;
        return this;
    }

    protected override async Task<ExecutionResult<CreatePostingResponse, CreatePostingVerification>> Execute(UseCaseDsl app)
    {
        var result = await app.RLS.CreatePosting().WithTitle(_title).WithDescription(_description)
            .WithLanguageRequirements(_languageRequirements).Execute();
        return new ExecutionResult<CreatePostingResponse, CreatePostingVerification>(result);
    }
}
