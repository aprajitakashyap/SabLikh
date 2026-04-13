using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SabLikh.Api.Common;
using SabLikh.Application.Abstractions.Services;
using SabLikh.Application.Contracts;

namespace SabLikh.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
public sealed class TagsController(ITagsService tagsService) : ControllerBase
{
    [HttpGet("tags")]
    [ProducesResponseType<IReadOnlyList<TagResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TagResponse>>> List(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        return Ok(await tagsService.ListAsync(userId, cancellationToken));
    }

    [HttpPost("tags")]
    [ProducesResponseType<TagResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TagResponse>> Create([FromBody] CreateTagRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var response = await tagsService.CreateAsync(userId, request, cancellationToken);
        return Created($"/api/v1/tags/{response.Id}", response);
    }

    [HttpDelete("tags/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        await tagsService.DeleteAsync(userId, id, cancellationToken);
        return NoContent();
    }

    [HttpPost("notes/{noteId:guid}/tags/{tagId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Assign(Guid noteId, Guid tagId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        await tagsService.AssignToNoteAsync(userId, noteId, tagId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("notes/{noteId:guid}/tags/{tagId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Remove(Guid noteId, Guid tagId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        await tagsService.RemoveFromNoteAsync(userId, noteId, tagId, cancellationToken);
        return NoContent();
    }
}
