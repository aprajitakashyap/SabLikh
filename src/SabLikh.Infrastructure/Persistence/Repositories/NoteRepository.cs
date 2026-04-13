using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using SabLikh.Application.Abstractions.Persistence;
using SabLikh.Application.Common;
using SabLikh.Domain.Entities;

namespace SabLikh.Infrastructure.Persistence.Repositories;

public sealed class NoteRepository(AppDbContext dbContext) : INoteRepository
{
    public async Task<PagedResult<Note>> SearchAsync(
        Guid userId,
        string? query,
        IReadOnlyCollection<string> tagNames,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var normalizedTags = tagNames
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().ToLowerInvariant())
            .Distinct()
            .ToArray();

        IQueryable<Note> notes = dbContext.Notes
            .Where(x => x.UserId == userId && !x.IsDeleted);

        if (normalizedTags.Length > 0)
        {
            notes = notes.Where(note =>
                note.NoteTags.Select(link => link.Tag!.Name)
                    .Distinct()
                    .Count(tag => normalizedTags.Contains(tag)) == normalizedTags.Length);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var normalizedQuery = query.Trim();
            var tsQuery = EF.Functions.PlainToTsQuery("english", normalizedQuery);

            notes = notes
                .Where(note => EF.Property<NpgsqlTsVector>(note, "search_vector").Matches(tsQuery))
                .OrderByDescending(note => EF.Property<NpgsqlTsVector>(note, "search_vector").Rank(tsQuery))
                .ThenByDescending(note => note.UpdatedAt);
        }
        else
        {
            notes = notes.OrderByDescending(note => note.UpdatedAt);
        }

        var totalCount = await notes.CountAsync(cancellationToken);
        var items = await notes
            .Include(x => x.NoteTags)
            .ThenInclude(x => x.Tag)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Note>(items, totalCount, page, pageSize);
    }

    public Task<Note?> GetByIdForUserAsync(Guid userId, Guid noteId, CancellationToken cancellationToken) =>
        dbContext.Notes
            .Include(x => x.NoteTags)
            .ThenInclude(x => x.Tag)
            .SingleOrDefaultAsync(x => x.UserId == userId && x.Id == noteId && !x.IsDeleted, cancellationToken);

    public Task AddAsync(Note note, CancellationToken cancellationToken) =>
        dbContext.Notes.AddAsync(note, cancellationToken).AsTask();
}
