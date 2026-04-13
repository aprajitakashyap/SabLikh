namespace SabLikh.Application.Contracts;

public sealed record CreateTagRequest(string Name);

public sealed record TagResponse(Guid Id, string Name, int NoteCount);
