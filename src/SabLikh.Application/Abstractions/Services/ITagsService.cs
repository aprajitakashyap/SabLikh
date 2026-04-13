using SabLikh.Application.Contracts;

namespace SabLikh.Application.Abstractions.Services;

public interface ITagsService
{
    Task<IReadOnlyList<TagResponse>> ListAsync(Guid userId, CancellationToken cancellationToken);
    Task<TagResponse> CreateAsync(Guid userId, CreateTagRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid userId, Guid tagId, CancellationToken cancellationToken);
    Task AssignToNoteAsync(Guid userId, Guid noteId, Guid tagId, CancellationToken cancellationToken);
    Task RemoveFromNoteAsync(Guid userId, Guid noteId, Guid tagId, CancellationToken cancellationToken);
}
