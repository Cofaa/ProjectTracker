using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectTracker.Data;
using ProjectTracker.Models;
using System.ComponentModel.DataAnnotations;

namespace ProjectTracker.Controllers.Api;

[ApiController]
[Route("api/comments")]
[Authorize] // mora biti ulogovan
public class TaskCommentsApiController : ControllerBase
{
    private readonly AppDbContext _ctx;
    private readonly UserManager<AppUser> _um;
    public TaskCommentsApiController(AppDbContext ctx, UserManager<AppUser> um)
    {
        _ctx = ctx; _um = um;
    }

    private string CurrentUserId => _um.GetUserId(User)!;

    private async Task<bool> IsProjectMemberAsync(int projectId) =>
        User.IsInRole("Admin") ||
        await _ctx.Participations.AnyAsync(p => p.ProjectId == projectId && p.UserId == CurrentUserId);

    // DTO-i za JSON ulaz/izlaz
    public class CommentCreateDto
    {
        [Required] public int TaskId { get; set; }
        [Required, StringLength(4000)] public string Text { get; set; } = "";
    }
    public class CommentUpdateDto
    {
        [Required, StringLength(4000)] public string Text { get; set; } = "";
    }

    // POST /api/comments
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CommentCreateDto dto)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var task = await _ctx.TaskItems.FirstOrDefaultAsync(t => t.Id == dto.TaskId);
        if (task == null) return NotFound(new { message = "Task not found" });

        if (!await IsProjectMemberAsync(task.ProjectId)) return Forbid();

        var c = new TaskComment
        {
            TaskItemId = task.Id,
            UserId = CurrentUserId,
            Text = dto.Text.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _ctx.TaskComments.Add(c);
        await _ctx.SaveChangesAsync();

        // vrati minimalni JSON za render u UI
        var user = await _um.FindByIdAsync(CurrentUserId);
        return Ok(new
        {
            id = c.Id,
            text = c.Text,
            createdAt = c.CreatedAt,
            userName = user?.UserName ?? "User",
            userId = c.UserId
        });
    }

    // PUT /api/comments/{id}   (BONUS: edit)
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Edit(int id, [FromBody] CommentUpdateDto dto)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var c = await _ctx.TaskComments.Include(x => x.TaskItem).FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();

        if (!await IsProjectMemberAsync(c.TaskItem.ProjectId)) return Forbid();
        if (c.UserId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();

        c.Text = dto.Text.Trim();
        c.UpdatedAt = DateTime.UtcNow;
        await _ctx.SaveChangesAsync();

        return Ok(new { id = c.Id, text = c.Text, updatedAt = c.UpdatedAt });
    }

    // DELETE /api/comments/{id}
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await _ctx.TaskComments.Include(x => x.TaskItem).FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();

        if (!await IsProjectMemberAsync(c.TaskItem.ProjectId)) return Forbid();
        if (c.UserId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();

        _ctx.TaskComments.Remove(c);
        await _ctx.SaveChangesAsync();

        return Ok(new { id });
    }
}
