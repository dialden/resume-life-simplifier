using DialDen.RLS.Abstractions.Postings;
using DialDen.RLS.Postings;
using DialDen.RLS.Abstractions.Applications;
using DialDen.RLS.JobApplications;
using Microsoft.Extensions.DependencyInjection;

namespace DialDen.RLS.DependencyInjection;

public static class CoreServiceCollectionExtensions
{
    public static IServiceCollection AddRLSCore(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<ICreatePosting, CreatePosting>();
        services.AddScoped<IPublishPosting, PublishPosting>();
        services.AddScoped<IViewPosting, ViewPosting>();
        services.AddScoped<IViewPublicListing, ViewPublicListing>();
        services.AddScoped<IListPostings, ListPostings>();
        services.AddScoped<IJobSites, Postings.JobSites>();
        services.AddScoped<IRegisterJobSites, RegisterJobSites>();
        services.AddScoped<IPublishOnJobSite, PublishOnJobSite>();
        services.AddScoped<IApplications, Applications>();
        services.AddScoped<IExtractApplicationInformation, ExtractApplicationInformation>();
        services.AddScoped<IRecordInformationExtractionFailure, RecordInformationExtractionFailure>();
        services.AddScoped<ICompareApplication, CompareApplication>();
        services.AddScoped<IReviewApplicationEducation, ReviewApplicationEducation>();
        services.AddScoped<IReviewApplicationLanguage, ReviewApplicationLanguage>();

        return services;
    }
}
