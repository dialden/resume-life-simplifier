using System.Globalization;
using DialDen.RLS.Tests.Core.Drivers.RLS;
using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;

namespace DialDen.RLS.Tests.Core.Dsl.UseCases;

public sealed class PublishPostingConcurrently(IRLSDriver driver, UseCaseContext context)
    : RLSUseCase<ConcurrentPublicationOutcome, ConcurrentPublicationVerification>(driver, context)
{
    private string[] _jobSiteIds = [];

    public PublishPostingConcurrently ToJobSites(string[] jobSiteIds)
    {
        _jobSiteIds = jobSiteIds;
        return this;
    }

    public override async Task<RLSUseCaseResult<ConcurrentPublicationOutcome, ConcurrentPublicationVerification>> Execute()
    {
        var id = int.Parse(Context.GetResultValue(Scenario.ScenarioDefaults.PostingId)
            ?? throw new InvalidOperationException("The posting has not been created."), CultureInfo.InvariantCulture);
        var result = await Driver.PublishPostingConcurrently(id, _jobSiteIds);
        return new(result, Context, (response, ctx) => new ConcurrentPublicationVerification(response, ctx));
    }
}
