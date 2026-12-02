using System.Data;
using DialDen.RLS.Abstractions.Postings;
using DialDen.RLS.Postings;
using Microsoft.EntityFrameworkCore;

namespace DialDen.RLS.Infrastructure.Postings;

internal sealed class EntityFrameworkPostingsArchive(RLSContext context) : IPostingsArchive
{
    public async Task<Posting> Add(Posting posting, CancellationToken cancellationToken)
    {
        context.Postings.Add(posting);
        await context.SaveChangesAsync(cancellationToken);

        return posting;
    }

    public async Task<Posting?> FindById(int postingId, CancellationToken cancellationToken)
    {
        // Tracked, so Save can detect changes made after the posting was found.
        return await context.Postings.SingleOrDefaultAsync(
            entity => entity.Id == postingId, cancellationToken);
    }

    public async Task Save(Posting posting, CancellationToken cancellationToken)
    {
        var entry = context.Entry(posting);
        if (entry.State == EntityState.Detached)
            throw new InvalidOperationException("Only a tracked posting can be saved.");

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // Lock and check the posting before inserting pending publications or outbox messages.
        await context.Database.SqlQuery<int>(
            $"""SELECT id AS "Value" FROM postings WHERE id = {posting.Id} FOR UPDATE""")
            .ToArrayAsync(cancellationToken);
        var stored = await entry.GetDatabaseValuesAsync(cancellationToken);
        if (stored is null || entry.Metadata.GetProperties().Where(property => property.IsConcurrencyToken)
            .Any(property => !Equals(entry.OriginalValues[property], stored[property])))
            throw new PostingChangedConcurrentlyException();

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
            when (exception.Entries.Any(conflict => ReferenceEquals(conflict.Entity, posting)))
        {
            throw new PostingChangedConcurrentlyException();
        }
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<PostingList> List(int pageNumber, int postingsPerPage, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageNumber);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(postingsPerPage);
        var offset = ((long)pageNumber - 1) * postingsPerPage;

        // Both queries must observe the same snapshot if postings change concurrently.
        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.RepeatableRead, cancellationToken);
        var totalPostings = await context.Postings.LongCountAsync(cancellationToken);
        var entities = offset >= totalPostings
            ? []
            : await context.Postings
                .AsNoTracking()
                .OrderBy(entity => entity.Id)
                .Skip(checked((int)offset))
                .Take(postingsPerPage)
                .ToListAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new PostingList(entities.ToArray(), totalPostings);
    }
}
