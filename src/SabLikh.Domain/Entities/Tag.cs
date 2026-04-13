namespace SabLikh.Domain.Entities;

public sealed class Tag
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public User? User { get; set; }
    public ICollection<NoteTag> NoteTags { get; set; } = [];
}
