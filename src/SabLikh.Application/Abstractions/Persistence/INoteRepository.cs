using SabLikh.Application.Common;
using SabLikh.Domain.Entities;

namespace SabLikh.Application.Abstractions.Persistence;

public interface INoteRepository
{
    Task<PagedResult<Note>> SearchAsync(
        Guid userId,
        string? query,
        IReadOnlyCollection<string> tagNames,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<Note?> GetByIdForUserAsync(Guid userId, Guid noteId, CancellationToken cancellationToken);
    Task AddAsync(Note note, CancellationToken cancellationToken);
}
