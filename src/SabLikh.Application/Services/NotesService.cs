using SabLikh.Application.Abstractions.Persistence;
using SabLikh.Application.Abstractions.Services;
using SabLikh.Application.Common;
using SabLikh.Application.Common.Exceptions;
using SabLikh.Application.Contracts;
using SabLikh.Domain.Entities;

namespace SabLikh.Application.Services;

public sealed class NotesService(
    INoteRepository noteRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : INotesService
{
    private const int MaxTitleLength = 255;
    private const int MaxContentLength = 500 * 1024;

    public async Task<PagedResult<NoteListItemResponse>> ListAsync(Guid userId, NotesQueryRequest request, CancellationToken cancellationToken)
    {
        ValidateQuery(request);

        var result = await noteRepository.SearchAsync(
            userId,
            request.Query,
            request.Tags,
            request.Page,
            request.PageSize,
            cancellationToken);

        return new PagedResult<NoteListItemResponse>(
            result.Items.Select(MapListItem).ToList(),
            result.TotalCount,
            result.Page,
            result.PageSize);
    }

    public async Task<NoteDetailResponse> GetAsync(Guid userId, Guid noteId, CancellationToken cancellationToken)
    {
        var note = await noteRepository.GetByIdForUserAsync(userId, noteId, cancellationToken)
            ?? throw new NotFoundException("Note not found.");

        return new NoteDetailResponse(
            note.Id,
            note.Title,
            note.Content,
            note.NoteTags.Select(x => x.Tag?.Name ?? string.Empty).Where(x => !string.IsNullOrWhiteSpace(x)).Order().ToList(),
            note.CreatedAt,
            note.UpdatedAt);
    }

    public async Task<NoteWriteResponse> CreateAsync(Guid userId, CreateNoteRequest request, CancellationToken cancellationToken)
    {
        ValidateWrite(request.Title, request.Content);

        var now = timeProvider.GetUtcNow();
        var note = new Note
        {
            UserId = userId,
            Title = NormalizeTitle(request.Title),
            Content = request.Content.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        await noteRepository.AddAsync(note, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new NoteWriteResponse(note.Id, note.Title, note.UpdatedAt);
    }

    public async Task<NoteWriteResponse> UpdateAsync(Guid userId, Guid noteId, UpdateNoteRequest request, CancellationToken cancellationToken)
    {
        ValidateWrite(request.Title, request.Content);

        var note = await noteRepository.GetByIdForUserAsync(userId, noteId, cancellationToken)
            ?? throw new NotFoundException("Note not found.");

        note.Title = NormalizeTitle(request.Title);
        note.Content = request.Content.Trim();
        note.UpdatedAt = timeProvider.GetUtcNow();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new NoteWriteResponse(note.Id, note.Title, note.UpdatedAt);
    }

    public async Task DeleteAsync(Guid userId, Guid noteId, CancellationToken cancellationToken)
    {
        var note = await noteRepository.GetByIdForUserAsync(userId, noteId, cancellationToken)
            ?? throw new NotFoundException("Note not found.");

        note.IsDeleted = true;
        note.DeletedAt = timeProvider.GetUtcNow();
        note.UpdatedAt = note.DeletedAt.Value;

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static NoteListItemResponse MapListItem(Note note)
    {
        var excerpt = note.Content.Length <= 140
            ? note.Content
            : $"{note.Content[..140].Trim()}...";

        return new NoteListItemResponse(
            note.Id,
            note.Title,
            excerpt,
            note.NoteTags.Select(x => x.Tag?.Name ?? string.Empty).Where(x => !string.IsNullOrWhiteSpace(x)).Order().ToList(),
            note.CreatedAt,
            note.UpdatedAt);
    }

    private static void ValidateQuery(NotesQueryRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.Page <= 0)
        {
            errors["page"] = ["Page must be greater than zero."];
        }

        if (request.PageSize is <= 0 or > 50)
        {
            errors["pageSize"] = ["Page size must be between 1 and 50."];
        }

        if (!string.IsNullOrWhiteSpace(request.Query) && request.Query.Trim().Length < 2)
        {
            errors["q"] = ["Search query must be at least 2 characters long."];
        }

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }
    }

    private static void ValidateWrite(string title, string content)
    {
        var errors = new Dictionary<string, string[]>();

        if (NormalizeTitle(title).Length > MaxTitleLength)
        {
            errors["title"] = [$"Title must be {MaxTitleLength} characters or fewer."];
        }

        if ((content ?? string.Empty).Length > MaxContentLength)
        {
            errors["content"] = [$"Note content must be {MaxContentLength} bytes or fewer."];
        }

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }
    }

    private static string NormalizeTitle(string title)
    {
        var normalized = title?.Trim() ?? string.Empty;
        return string.IsNullOrWhiteSpace(normalized) ? "Untitled" : normalized;
    }
}
