namespace SabLikh.Application.Contracts;

public sealed record NotesQueryRequest(
    string? Query,
    IReadOnlyCollection<string> Tags,
    int Page = 1,
    int PageSize = 20);

public sealed record CreateNoteRequest(string Title, string Content);

public sealed record UpdateNoteRequest(string Title, string Content);

public sealed record NoteListItemResponse(
    Guid Id,
    string Title,
    string Excerpt,
    IReadOnlyList<string> Tags,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record NoteDetailResponse(
    Guid Id,
    string Title,
    string Content,
    IReadOnlyList<string> Tags,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record NoteWriteResponse(Guid Id, string Title, DateTimeOffset UpdatedAt);
