using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Client;
using ProjectTracker.Data;
using ProjectTracker.Models;

namespace ProjectTracker.Controllers
{

    [Authorize(Roles = "Admin")]
    public class ParticipationsController : Controller
    {
        private readonly AppDbContext _context;
        public ParticipationsController(AppDbContext context) => _context = context;

        // GET: Participations/Create?projectId=5
        public async Task<IActionResult> Create(int? projectId)
        {
            ViewData["ProjectId"] = projectId is null
            ? new SelectList(_context.Projects, "Id", "Name")
            : new SelectList(await _context.Projects.Where(p => p.Id == projectId).ToListAsync(), "Id", "Name", projectId);

            ViewData["UserId"] = new SelectList(_context.Users, "Id", "Email");
            ViewData["RoleOnProject"] = new SelectList(new[] { "Member", "Manager" });

            return View();
        }

        // POST: Participations/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("UserId,ProjectId,RoleOnProject")] Participation p)
        {
            // spreči duplikate
            bool exists = await _context.Participations.AnyAsync(x => x.UserId == p.UserId && x.ProjectId == p.ProjectId);
            if (exists)
            {
                ModelState.AddModelError("", "Korisnik je već član ovog projekta.");
            }

            if (!ModelState.IsValid)
            {
                foreach (var e in ModelState.Values.SelectMany(v => v.Errors))
                    Console.WriteLine($"ModelError: {e.ErrorMessage}");

                ViewData["ProjectId"] = new SelectList(_context.Projects, "Id", "Name", p.ProjectId);
                ViewData["UserId"] = new SelectList(_context.Users, "Id", "Email", p.UserId);
                ViewData["RoleOnProject"] = new SelectList(new[] { "Member", "Manager" }, p.RoleOnProject); //Generisan Properti Proveriti
                return View(p);
            }

            _context.Participations.Add(p);
            await _context.SaveChangesAsync();
            return RedirectToAction("Details", "Projects", new { id = p.ProjectId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string userId, int projectId)
        {
            var entity = await _context.Participations.FindAsync(userId, projectId);
            if (entity != null)
            {
                _context.Participations.Remove(entity);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Details", "Projects", new { id = projectId });
        }
    }
}
