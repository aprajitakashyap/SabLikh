using SabLikh.Application.Common;
using SabLikh.Application.Contracts;

namespace SabLikh.Application.Abstractions.Services;

public interface INotesService
{
    Task<PagedResult<NoteListItemResponse>> ListAsync(Guid userId, NotesQueryRequest request, CancellationToken cancellationToken);
    Task<NoteDetailResponse> GetAsync(Guid userId, Guid noteId, CancellationToken cancellationToken);
    Task<NoteWriteResponse> CreateAsync(Guid userId, CreateNoteRequest request, CancellationToken cancellationToken);
    Task<NoteWriteResponse> UpdateAsync(Guid userId, Guid noteId, UpdateNoteRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid userId, Guid noteId, CancellationToken cancellationToken);
}
