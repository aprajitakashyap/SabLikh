using SabLikh.Domain.Entities;

namespace SabLikh.Application.Abstractions.Persistence;

public interface ITagRepository
{
    Task<IReadOnlyList<Tag>> ListForUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<Tag?> GetByIdForUserAsync(Guid userId, Guid tagId, CancellationToken cancellationToken);
    Task<bool> ExistsForUserAsync(Guid userId, string normalizedName, CancellationToken cancellationToken);
    Task AddAsync(Tag tag, CancellationToken cancellationToken);
    void Remove(Tag tag);
}
