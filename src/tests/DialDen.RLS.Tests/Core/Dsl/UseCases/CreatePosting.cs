using DialDen.RLS.Tests.Core.Drivers.RLS;
using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;

namespace DialDen.RLS.Tests.Core.Dsl.UseCases;

public class CreatePosting : RLSUseCase<CreatePostingResponse, CreatePostingVerification>
{
    private string _title = "Software Engineer";
    private string _description = "Build and maintain software for our customers.";
    private string? _requiredEducation;
    private LanguageRequirements? _languageRequirements;

    public CreatePosting WithLanguageRequirements(LanguageRequirements? requirements)
    {
        _languageRequirements = requirements;
        return this;
    }

    public CreatePosting WithRequiredEducation(string? requiredEducation)
    {
        _requiredEducation = requiredEducation;
        return this;
    }

    public CreatePosting WithDescription(string description)
    {
        _description = description;
        return this;
    }

    public CreatePosting(IRLSDriver driver, UseCaseContext context) : base(driver, context)
    {
    }

    public CreatePosting WithTitle(string title)
    {
        _title = title;
        return this;
    }

    public override async Task<RLSUseCaseResult<CreatePostingResponse, CreatePostingVerification>> Execute()
    {
        var result = await Driver.CreatePosting(_title, _description, _requiredEducation, _languageRequirements);
        return new RLSUseCaseResult<CreatePostingResponse, CreatePostingVerification>(
            result,
            Context,
            (response, ctx) => new CreatePostingVerification(response, ctx));
    }
}
