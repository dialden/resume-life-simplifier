using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using DialDen.RLS.Tests.Core.Dsl.UseCases;

namespace DialDen.RLS.Tests.Core.Dsl.Scenario.When;

public sealed class WhenPublishPostingConcurrently(UseCaseDsl app, ScenarioDsl scenario, Func<Task> setup)
    : BaseWhen<ConcurrentPublicationOutcome, ConcurrentPublicationVerification>(app, scenario, setup)
{
    private string[] _jobSiteIds = [];

    public WhenPublishPostingConcurrently ToJobSites(params string[] jobSiteIds)
    {
        _jobSiteIds = jobSiteIds;
        return this;
    }

    protected override async Task<ExecutionResult<ConcurrentPublicationOutcome, ConcurrentPublicationVerification>> Execute(
        UseCaseDsl app)
    {
        await app.ExternalSystems.JobSites.ConfigureForPosting(ScenarioDefaults.PostingId, _jobSiteIds);
        return new(await app.RLS.PublishPostingConcurrently().ToJobSites(_jobSiteIds).Execute());
    }
}
