using SabLikh.Application.Abstractions.Persistence;
using SabLikh.Application.Abstractions.Services;
using SabLikh.Application.Common.Exceptions;
using SabLikh.Application.Contracts;
using SabLikh.Domain.Entities;

namespace SabLikh.Application.Services;

public sealed class TagsService(
    ITagRepository tagRepository,
    INoteRepository noteRepository,
    IUnitOfWork unitOfWork) : ITagsService
{
    public async Task<IReadOnlyList<TagResponse>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        var tags = await tagRepository.ListForUserAsync(userId, cancellationToken);
        return tags
            .OrderBy(tag => tag.Name)
            .Select(tag => new TagResponse(tag.Id, tag.Name, tag.NoteTags.Count))
            .ToList();
    }

    public async Task<TagResponse> CreateAsync(Guid userId, CreateTagRequest request, CancellationToken cancellationToken)
    {
        var normalizedName = NormalizeTagName(request.Name);
        if (await tagRepository.ExistsForUserAsync(userId, normalizedName, cancellationToken))
        {
            throw new ConflictException("That tag already exists.");
        }

        var tag = new Tag
        {
            UserId = userId,
            Name = normalizedName
        };

        await tagRepository.AddAsync(tag, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new TagResponse(tag.Id, tag.Name, 0);
    }

    public async Task DeleteAsync(Guid userId, Guid tagId, CancellationToken cancellationToken)
    {
        var tag = await tagRepository.GetByIdForUserAsync(userId, tagId, cancellationToken)
            ?? throw new NotFoundException("Tag not found.");

        tagRepository.Remove(tag);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task AssignToNoteAsync(Guid userId, Guid noteId, Guid tagId, CancellationToken cancellationToken)
    {
        var note = await noteRepository.GetByIdForUserAsync(userId, noteId, cancellationToken)
            ?? throw new NotFoundException("Note not found.");
        var tag = await tagRepository.GetByIdForUserAsync(userId, tagId, cancellationToken)
            ?? throw new NotFoundException("Tag not found.");

        var alreadyAssigned = note.NoteTags.Any(x => x.TagId == tagId);
        if (!alreadyAssigned)
        {
            note.NoteTags.Add(new NoteTag
            {
                NoteId = note.Id,
                TagId = tag.Id,
                Note = note,
                Tag = tag
            });

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task RemoveFromNoteAsync(Guid userId, Guid noteId, Guid tagId, CancellationToken cancellationToken)
    {
        var note = await noteRepository.GetByIdForUserAsync(userId, noteId, cancellationToken)
            ?? throw new NotFoundException("Note not found.");

        var existingLink = note.NoteTags.FirstOrDefault(x => x.TagId == tagId);
        if (existingLink is null)
        {
            return;
        }

        note.NoteTags.Remove(existingLink);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static string NormalizeTagName(string name)
    {
        var normalized = name.Trim().ToLowerInvariant();
        var isValid = normalized.Length is > 0 and <= 50
            && normalized.All(c => char.IsLetterOrDigit(c) || c == '-');

        if (!isValid)
        {
            throw new RequestValidationException(new Dictionary<string, string[]>
            {
                ["name"] = ["Tag names must be 1-50 characters and use letters, numbers, or hyphens only."]
            });
        }

        return normalized;
    }
}
