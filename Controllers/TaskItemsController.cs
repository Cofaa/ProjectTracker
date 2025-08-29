using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProjectTracker.Data;
using ProjectTracker.Models;
using System.Globalization;
using System.Threading.Tasks;
using TaskStatus = ProjectTracker.Models.TaskStatus;

[Authorize]
public class TaskItemsController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<AppUser> _userManager;

    public TaskItemsController(AppDbContext ctx, UserManager<AppUser> um)
    {
        _context = ctx; _userManager = um;
    }


    private async Task<IActionResult> GuardOrForbidAsync(int projectId)
    {
        if (User.IsInRole("Admin")) return null!;
        var userId = _userManager.GetUserId(User)!;
        bool isMember = await _context.Participations
            .AnyAsync(p => p.ProjectId == projectId && p.UserId == userId);
        return isMember ? null! : Forbid();
    }


    /*
    private async Task GuardProjectAccessAsync(int projectId)
    {
        if (User.IsInRole("Admin")) return;
        var userId = _userManager.GetUserId(User)!;
        bool isMember = await _context.Participations.AnyAsync(p => p.ProjectId == projectId && p.UserId == userId);
        if (!isMember) throw new UnauthorizedAccessException("Niste član ovog projekta.");
    }
    */
    public async Task<IActionResult> Index(int projectId,
    string? q,
    int? statusId,
    string sortBy = "created",   // title|status|due|created
    string sortDir = "desc",     // asc|desc
    int page = 1,
    int pageSize = 10)
    {

        var userId = _userManager.GetUserId(User)!;
        ViewBag.CanCreate = User.IsInRole("Admin") || await _context.Participations
            .AnyAsync(p => p.ProjectId == projectId && p.UserId == userId);

        await GuardOrForbidAsync(projectId);

        var query = _context.TaskItems
            .Include(t => t.TaskStatus)
            .Where(t => t.ProjectId == projectId);

        // SEARCH
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(t => t.Title.Contains(q) || (t.Description ?? "").Contains(q));

        // FILTER
        if (statusId.HasValue)
            query = query.Where(t => t.TaskStatusId == statusId.Value);

        // SORT
        bool asc = string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);
        query = (sortBy?.ToLower()) switch
        {
            "title" => asc ? query.OrderBy(t => t.Title) : query.OrderByDescending(t => t.Title),
            "status" => asc ? query.OrderBy(t => t.TaskStatus!.Name) : query.OrderByDescending(t => t.TaskStatus!.Name),
            "due" => asc ? query.OrderBy(t => t.DueDate) : query.OrderByDescending(t => t.DueDate),
            _ => asc ? query.OrderBy(t => t.CreatedAt) : query.OrderByDescending(t => t.CreatedAt), // created (default)
        };

        // COUNT + PAGE
        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // za filter dropdown
        ViewBag.TaskStatuses = await _context.TaskStatuses
            .OrderBy(s => s.Name)
            .ToListAsync();

        // viewbag-ovi za pager i linkove
        ViewBag.ProjectId = projectId;
        ViewBag.Total = total;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Q = q;
        ViewBag.StatusId = statusId;
        ViewBag.SortBy = sortBy;
        ViewBag.SortDir = asc ? "asc" : "desc"; // normalizovano
        ViewBag.IsAdmin = User.IsInRole("Admin");
        ViewBag.IsManager = await _context.Participations
            .AnyAsync(p => p.ProjectId == projectId && p.UserId == userId && p.RoleOnProject == "Manager");

        return View(items);
    }

    // CREATE (GET)
    public async Task<IActionResult> Create(int projectId)
    {
        await GuardOrForbidAsync(projectId);
        ViewData["ProjectId"] = projectId;
        ViewData["TaskStatusId"] = new SelectList(_context.TaskStatuses, "Id", "Name");
        return View();
    }

    // Fix for CS0266 and CS8629 in the Create (POST) action
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TaskCreateVM vm)
    {
        if (!ModelState.IsValid)
        {
            ViewData["TaskStatusId"] = new SelectList(_context.TaskStatuses, "Id", "Name", vm.TaskStatusId);
            return View(vm);
        }

        if (vm.TaskStatusId == null)
        {
            ModelState.AddModelError(nameof(vm.TaskStatusId), "Task status is required.");
            ViewData["TaskStatusId"] = new SelectList(_context.TaskStatuses, "Id", "Name", vm.TaskStatusId);
            return View(vm);
        }

        var t = new TaskItem
        {
            ProjectId = vm.ProjectId,
            Title = vm.Title,
            Description = vm.Description,
            TaskStatusId = vm.TaskStatusId.Value,
            DueDate = vm.DueDate,
            // Ako TaskItem nema StoryPoints, preskoči;
            // ako ima, mapiraj: StoryPoints = vm.StoryPoints
        };

        _context.TaskItems.Add(t);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { projectId = vm.ProjectId });
    }


    private string CurrentUserId => _userManager.GetUserId(User)!;

    // GET: TaskItems/Details/5

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var taskItem = await _context.TaskItems
            .Include(t => t.TaskStatus)
            .Include(t => t.Project)
            .Include(t => t.Comments).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (taskItem == null) return NotFound();
        await GuardOrForbidAsync(taskItem.ProjectId);
        var userId = _userManager.GetUserId(User)!;
        ViewBag.CanComment = User.IsInRole("Admin") ||
        await _context.Participations.AnyAsync(p => p.ProjectId == taskItem.ProjectId && p.UserId == userId);

        ViewBag.CanEdit = User.IsInRole("Admin") || await _context.Participations
            .AnyAsync(p => p.ProjectId == taskItem.ProjectId && p.UserId == CurrentUserId);
        return View(taskItem);
    }

    //POST : TaskItems/Comment
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddComment(int taskId, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            TempData["Error"] = "Komentar ne može biti prazan.";
            return RedirectToAction(nameof(Details), new { id = taskId });
        }

        var taskItem = await _context.TaskItems.FindAsync(taskId);
        if (taskItem == null) return NotFound();

        await GuardOrForbidAsync(taskItem.ProjectId);

        var comment = new TaskComment
        {
            TaskItemId = taskId,
            Text = text.Trim(),
            CreatedAt = DateTime.UtcNow,
            UserId = CurrentUserId
        };

        _context.TaskComments.Add(comment);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = taskId });
    }


    //GET: TaskItems/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _context.TaskComments
            .Include(x => x.TaskItem)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();

        await GuardOrForbidAsync(c.TaskItem.ProjectId);

        if (c.UserId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();
        return View(c);
    }

    //POST: TaskItems/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string text)
    {
        var c = await _context.TaskComments
            .Include(x => x.TaskItem)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        await GuardOrForbidAsync(c.TaskItem.ProjectId);
        if (c.UserId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();
        if (!ModelState.IsValid) return View(c);

        c.Text = text.Trim();
        c.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id = c.TaskItemId });
    }
    //POST: TaskItems/Delete/5

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteComment(int id)
    {
        var c = await _context.TaskComments
            .Include(x => x.TaskItem)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();

        await GuardOrForbidAsync(c.TaskItem.ProjectId);
        if (c.UserId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();
        _context.TaskComments.Remove(c);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = c.TaskItemId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Done(int id)
    {
        var task = await _context.TaskItems
            .Include(t => t.Project)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (task == null) return NotFound();

        // Provera: Admin ili Project Manager
        var userId = _userManager.GetUserId(User)!;
        bool isManager = await _context.Participations
            .AnyAsync(p => p.ProjectId == task.ProjectId && p.UserId == userId && p.RoleOnProject == "Manager");

        if (!User.IsInRole("Admin") && !isManager)
            return Forbid();

        // postavi status na "Done"
        var finishedStatus = await _context.TaskStatuses.FirstOrDefaultAsync(s => s.Name == "Done");
        if (finishedStatus == null)
        {
            finishedStatus = new TaskStatus { Name = "Done" };
            _context.TaskStatuses.Add(finishedStatus);
            await _context.SaveChangesAsync();
        }

        task.TaskStatusId = finishedStatus.Id;
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index), new { projectId = task.ProjectId });
    }
}
