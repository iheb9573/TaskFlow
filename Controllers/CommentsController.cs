using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data;
using TaskFlow.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace TaskFlow.Controllers
{
    [Authorize]
    public class CommentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CommentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST: Comments/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Content,TaskItemId")] Comment comment)
        {
            try
            {
                // Si le binding échoue, essayer de récupérer depuis Request.Form
                if (comment.TaskItemId == 0 && Request.Form.ContainsKey("TaskItemId"))
                {
                    int.TryParse(Request.Form["TaskItemId"], out int taskItemId);
                    comment.TaskItemId = taskItemId;
                }

                if (string.IsNullOrWhiteSpace(comment.Content) && Request.Form.ContainsKey("Content"))
                {
                    comment.Content = Request.Form["Content"].ToString();
                }

                // Auteur depuis l'utilisateur connecté
                comment.AuthorId = GetCurrentUserId();

                // Validation manuelle
                if (string.IsNullOrWhiteSpace(comment.Content))
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                    return Json(new { success = false, message = "Le contenu du commentaire est requis.", errors = errors });
                }

                if (comment.TaskItemId == 0)
                {
                    return Json(new { success = false, message = "L'ID de la tâche est requis." });
                }

                if (comment.AuthorId == 0)
                {
                    return Json(new { success = false, message = "Utilisateur non connecté." });
                }

                comment.CreatedAt = DateTime.Now;
                _context.Add(comment);
                await _context.SaveChangesAsync();

                // Créer un log d'activité
                var activityLog = new ActivityLog
                {
                    TaskItemId = comment.TaskItemId,
                    UserId = comment.AuthorId,
                    Action = "Commented",
                    Description = $"Un commentaire a été ajouté",
                    CreatedAt = DateTime.Now
                };
                _context.ActivityLogs.Add(activityLog);
                await _context.SaveChangesAsync();

                // Retourner le commentaire avec l'auteur pour l'afficher via AJAX
                var commentWithAuthor = await _context.Comments
                    .Include(c => c.Author)
                    .FirstOrDefaultAsync(c => c.Id == comment.Id);

                if (commentWithAuthor == null)
                {
                    return Json(new { success = false, message = "Erreur lors de la récupération du commentaire" });
                }

                return Json(new { 
                    success = true, 
                    comment = new {
                        id = commentWithAuthor.Id,
                        content = commentWithAuthor.Content,
                        createdAt = commentWithAuthor.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
                        authorName = commentWithAuthor.Author?.Name ?? "Inconnu"
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Erreur: {ex.Message}" });
            }
        }

        private int GetCurrentUserId()
        {
            var claim = User.FindFirst("MemberId");
            if (claim != null && int.TryParse(claim.Value, out var id))
            {
                return id;
            }
            return 0;
        }

        // POST: Comments/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var comment = await _context.Comments.FindAsync(id);
            if (comment != null)
            {
                _context.Comments.Remove(comment);
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }
    }
}
