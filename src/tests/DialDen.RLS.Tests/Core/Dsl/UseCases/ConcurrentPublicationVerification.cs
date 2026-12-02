using DialDen.RLS.Tests.Core.Drivers.RLS.Dtos;
using Shouldly;

namespace DialDen.RLS.Tests.Core.Dsl.UseCases;

public sealed class ConcurrentPublicationVerification(ConcurrentPublicationOutcome response, UseCaseContext context)
    : ResponseVerification<ConcurrentPublicationOutcome>(response, context)
{
    public void HasOneSuccessfulPublication()
    {
        Response.Published.ShouldBe(1);
        Response.Conflicted.ShouldBe(1);
    }
}
