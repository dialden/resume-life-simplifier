using DialDen.RLS.Abstractions.Postings;
using DialDen.RLS.Localization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace DialDen.RLS.API;

public static class PostingEndpoints
{
    public static IEndpointRouteBuilder MapPostingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/postings", async Task<Results<Created<CreatePostingResponse>, ValidationProblem>> (
                CreatePostingRequest request,
                [FromServices] ICreatePosting createPosting,
                IStringLocalizer<Messages> Localizer,
                CancellationToken cancellationToken) =>
            {
                try
                {
                    var posting = await createPosting.Create(request, cancellationToken);
                    return TypedResults.Created($"/postings/{posting.Id}", posting);
                }
                catch (InvalidPostingDescriptionException exception)
                {
                    return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["description"] = [exception.Message]
                    });
                }
                catch (InvalidLanguageRequirementsException)
                {
                    return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["languageRequirements"] = [Localizer["Api_InvalidLanguageRequirements"]]
                    });
                }
            })
            .WithName("CreatePosting")
            .WithSummary("Creates a job posting.")
            .Accepts<CreatePostingRequest>("application/json")
            .Produces<CreatePostingResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        app.MapGet("/postings", async Task<Results<Ok<ListPostingsResponse>, ValidationProblem>> (
                [FromServices] IListPostings listPostings,
                CancellationToken cancellationToken,
                int pageNumber = 1) =>
            {
                if (pageNumber < 1)
                {
                    return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["pageNumber"] = ["Page number must be greater than zero."]
                    });
                }

                return TypedResults.Ok(await listPostings.List(new ListPostingsRequest(pageNumber), cancellationToken));
            })
            .WithName("ListPostings")
            .WithSummary("Lists a page of ten job postings in identifier order.")
            .WithDescription("Use the one-based pageNumber query parameter (default 1). Returns items, totalCount, pageNumber, and pageSize. Pages beyond the library return an empty items array with the total count.")
            .Produces<ListPostingsResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        app.MapGet("/postings/{id:int}", async Task<IResult> (
                int id,
                [FromServices] IViewPosting viewPosting,
                CancellationToken cancellationToken) =>
            {
                var posting = await viewPosting.View(new ViewPostingRequest(id), cancellationToken);
                if (posting is null)
                {
                    return TypedResults.NotFound();
                }

                return TypedResults.Ok(posting);
            })
            .WithName("ViewPosting")
            .WithSummary("Retrieves a job posting by its identifier.")
            .Produces<ViewPostingResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        app.MapPatch("/postings/{id:int}", async Task<IResult> (
                int id,
                UpdatePostingRequest request,
                [FromServices] IPublishPosting publishPosting,
                IStringLocalizer<Messages> Localizer,
                CancellationToken cancellationToken) =>
            {
                if (request.Status is not PostingStatus.Published)
                {
                    return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["status"] = ["Only publishing a posting is currently supported."]
                    });
                }

                try
                {
                    var posting = await publishPosting.Publish(
                        new PublishPostingRequest(id) { JobSiteIds = request.JobSiteIds }, cancellationToken);
                    return posting is null
                        ? TypedResults.NotFound()
                        : TypedResults.Ok(posting);
                }
                catch (PostingAlreadyPublishedException exception)
                {
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status409Conflict, detail: exception.Message);
                }
                catch (InvalidJobSitesException exception)
                {
                    return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["jobSiteIds"] = [exception.Message]
                    });
                }
                catch (PostingUpdateConflictException)
                {
                    return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict,
                        detail: Localizer["Api_PostingUpdateConflict"]);
                }
            })
            .WithName("UpdatePosting")
            .WithSummary("Updates a job posting's status.")
            .Accepts<UpdatePostingRequest>("application/json")
            .Produces<PublishPostingResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem();

        return app;
    }
}
