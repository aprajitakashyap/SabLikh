using Microsoft.EntityFrameworkCore;
using SabLikh.Application.Abstractions.Persistence;
using SabLikh.Domain.Entities;

namespace SabLikh.Infrastructure.Persistence.Repositories;

public sealed class TagRepository(AppDbContext dbContext) : ITagRepository
{
    public async Task<IReadOnlyList<Tag>> ListForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await dbContext.Tags
            .Include(x => x.NoteTags)
            .Where(x => x.UserId == userId)
            .ToListAsync(cancellationToken);

    public Task<Tag?> GetByIdForUserAsync(Guid userId, Guid tagId, CancellationToken cancellationToken) =>
        dbContext.Tags
            .Include(x => x.NoteTags)
            .SingleOrDefaultAsync(x => x.UserId == userId && x.Id == tagId, cancellationToken);

    public Task<bool> ExistsForUserAsync(Guid userId, string normalizedName, CancellationToken cancellationToken) =>
        dbContext.Tags.AnyAsync(x => x.UserId == userId && x.Name == normalizedName, cancellationToken);

    public Task AddAsync(Tag tag, CancellationToken cancellationToken) =>
        dbContext.Tags.AddAsync(tag, cancellationToken).AsTask();

    public void Remove(Tag tag) => dbContext.Tags.Remove(tag);
}
