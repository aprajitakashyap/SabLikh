using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SabLikh.Api.Common;
using SabLikh.Application.Abstractions.Services;
using SabLikh.Application.Common;
using SabLikh.Application.Contracts;

namespace SabLikh.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/notes")]
public sealed class NotesController(INotesService notesService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<NoteListItemResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<NoteListItemResponse>>> List(
        [FromQuery(Name = "q")] string? query,
        [FromQuery] string? tags,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetUserId();
        var request = new NotesQueryRequest(
            query,
            SplitCsv(tags),
            page,
            pageSize);

        return Ok(await notesService.ListAsync(userId, request, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<NoteDetailResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<NoteDetailResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        return Ok(await notesService.GetAsync(userId, id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType<NoteWriteResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<NoteWriteResponse>> Create([FromBody] CreateNoteRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var response = await notesService.CreateAsync(userId, request, cancellationToken);
        return Created($"/api/v1/notes/{response.Id}", response);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<NoteWriteResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<NoteWriteResponse>> Update(Guid id, [FromBody] UpdateNoteRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        return Ok(await notesService.UpdateAsync(userId, id, request, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        await notesService.DeleteAsync(userId, id, cancellationToken);
        return NoContent();
    }

    private static IReadOnlyCollection<string> SplitCsv(string? csv) =>
        string.IsNullOrWhiteSpace(csv)
            ? []
            : csv.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}
