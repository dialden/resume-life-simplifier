using System.Runtime.CompilerServices;
using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using DialDen.RLS.Tests.Core.Dsl.UseCases;

namespace DialDen.RLS.Tests.Core.Dsl.Scenario.Then;

public class ThenPosting<TSuccessResponse, TSuccessVerification>
    where TSuccessVerification : ResponseVerification<TSuccessResponse>
{
    private readonly ThenStage<TSuccessResponse, TSuccessVerification> _stage;
    private readonly List<Action<object>> _verifications = [];
    private readonly List<Func<object, Task>> _observations = [];

    internal ThenPosting(ThenStage<TSuccessResponse, TSuccessVerification> stage)
    {
        _stage = stage;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> HasTitle(string expectedTitle)
    {
        _verifications.Add(v =>
        {
            if (v is not CreatePostingVerification creation)
            {
                throw new InvalidOperationException("Posting titles can only be verified when creating a posting.");
            }

            creation.HasTitle(expectedTitle);
        });
        return this;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> HasStatus(string expectedStatus)
    {
        _verifications.Add(v =>
        {
            if (v is not IPostingStatusVerification posting)
            {
                throw new InvalidOperationException("Posting status can only be verified for a posting operation.");
            }

            posting.HasStatus(expectedStatus);
        });
        return this;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> HasOneSuccessfulPublication()
    {
        _verifications.Add(v =>
        {
            if (v is not ConcurrentPublicationVerification publication)
                throw new InvalidOperationException("Concurrent publication verification requires simultaneous publication.");
            publication.HasOneSuccessfulPublication();
        });
        return this;
    }

    public TaskAwaiter GetAwaiter() => _stage.ExecuteAndDispose(Execute).GetAwaiter();

    public ThenPosting<TSuccessResponse, TSuccessVerification> HasRequiredEducation(string? requiredEducation)
    {
        _verifications.Add(v =>
        {
            if (v is not ViewPostingVerification view)
                throw new InvalidOperationException("Education can only be verified when viewing a posting.");
            view.HasRequiredEducation(requiredEducation);
        });
        return this;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> HasLanguageRequirements(
        string? frenchSpeaking = null, string? frenchWriting = null,
        string? englishSpeaking = null, string? englishWriting = null)
    {
        var expected = new LanguageRequirements(frenchSpeaking, frenchWriting, englishSpeaking, englishWriting);
        _verifications.Add(v =>
        {
            switch (v)
            {
                case CreatePostingVerification creation:
                    creation.HasLanguageRequirements(expected);
                    break;
                case ViewPostingVerification view:
                    view.HasLanguageRequirements(expected);
                    break;
                default:
                    throw new InvalidOperationException("Language requirements can only be verified when creating or viewing a posting.");
            }
        });
        return this;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> HasNoLanguageRequirements()
    {
        _verifications.Add(v =>
        {
            if (v is not ViewPostingVerification view)
                throw new InvalidOperationException("Language requirements can only be verified when viewing a posting.");
            view.HasLanguageRequirements(null);
        });
        return this;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> HasDescription(string description)
    {
        _verifications.Add(v =>
        {
            switch (v)
            {
                case CreatePostingVerification creation:
                    creation.HasDescription(description);
                    break;
                case ViewPostingVerification view:
                    view.HasDescription(description);
                    break;
                default:
                    throw new InvalidOperationException("Descriptions can only be verified when creating or viewing a posting.");
            }
        });
        return this;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> EventuallyHasJobSitePublication(
        string jobSiteId, string expectedStatus)
    {
        if (expectedStatus is not ("Succeeded" or "Failed"))
        {
            throw new ArgumentException("Expected a final publication status: Succeeded or Failed.", nameof(expectedStatus));
        }
        _observations.Add(async verification =>
        {
            if (verification is not PublishPostingVerification publication)
            {
                throw new InvalidOperationException("Eventual publication outcomes can only be verified after publishing.");
            }
            await _stage.App.RLS.ViewPosting().WithId(publication.Id).UntilJobSiteResponded(
                jobSiteId, TimeSpan.FromSeconds(30), expectedStatus);
        });
        return this;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> JobSiteReceivesEducation(
        string jobSiteId, string? text)
    {
        _observations.Add(async verification =>
        {
            if (verification is not PublishPostingVerification publication)
                throw new InvalidOperationException("Education can only be verified after publishing.");
            await _stage.App.RLS.ViewPosting().WithId(publication.Id).UntilJobSiteResponded(
                jobSiteId, TimeSpan.FromSeconds(30), "Succeeded");
            await _stage.App.ExternalSystems.JobSites.HasEducation(jobSiteId, publication.Id, text);
        });
        return this;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> JobSiteReceivesLanguageRequirements(
        string jobSiteId, string? frenchSpeaking = null, string? frenchWriting = null,
        string? englishSpeaking = null, string? englishWriting = null)
    {
        var expected = new LanguageRequirements(frenchSpeaking, frenchWriting, englishSpeaking, englishWriting);
        _observations.Add(async verification =>
        {
            if (verification is not PublishPostingVerification publication)
                throw new InvalidOperationException("Language requirements can only be verified after publishing.");
            await _stage.App.RLS.ViewPosting().WithId(publication.Id).UntilJobSiteResponded(
                jobSiteId, TimeSpan.FromSeconds(30), "Succeeded");
            await _stage.App.ExternalSystems.JobSites.HasLanguageRequirements(jobSiteId, publication.Id, expected);
        });
        return this;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> UpdatesToJobSitePublication(
        string jobSiteId, string expectedStatus)
    {
        _observations.Add(async verification =>
        {
            var id = verification switch
            {
                ViewPostingVerification viewed => viewed.Id,
                PublishPostingVerification published => published.Id,
                _ => throw new InvalidOperationException("Live publication updates require viewing or publishing a posting.")
            };
            await _stage.App.RLS.ViewPosting().WithId(id).WhileViewingUntilJobSitePublication(
                jobSiteId, expectedStatus, TimeSpan.FromSeconds(30));
        });
        return this;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> HasJobSitePublication(string jobSiteId, string expectedStatus)
    {
        _verifications.Add(v =>
        {
            if (v is not IJobSitePublicationVerification posting)
            {
                throw new InvalidOperationException("Job-site publications can only be verified for publishing or viewing a posting.");
            }
            posting.HasJobSitePublication(jobSiteId, expectedStatus);
        });
        return this;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> HasNoJobSitePublications()
    {
        _verifications.Add(v =>
        {
            if (v is not IJobSitePublicationVerification posting)
            {
                throw new InvalidOperationException("Job-site publications can only be verified for publishing or viewing a posting.");
            }
            posting.HasNoJobSitePublications();
        });
        return this;
    }

    public ThenPosting<TSuccessResponse, TSuccessVerification> HasJobSitePublicationCount(int count)
    {
        _verifications.Add(v =>
        {
            if (v is not IJobSitePublicationVerification posting)
            {
                throw new InvalidOperationException("Job-site publications can only be verified for publishing or viewing a posting.");
            }
            posting.HasJobSitePublicationCount(count);
        });
        return this;
    }

    private async Task Execute()
    {
        var result = await _stage.GetExecutionResult();
        var verification = result.Result.ShouldSucceed();

        foreach (var check in _verifications)
        {
            check(verification);
        }
        foreach (var observation in _observations)
        {
            await observation(verification);
        }
    }
}
