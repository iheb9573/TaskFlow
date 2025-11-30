using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data;
using TaskFlow.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace TaskFlow.Controllers
{
    [Authorize]
    public class TasksController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TasksController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Tasks/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var taskItem = await _context.TaskItems
                .Include(t => t.Column)
                .ThenInclude(c => c.Board)
                .Include(t => t.AssignedTo)
                .Include(t => t.Comments.OrderByDescending(c => c.CreatedAt))
                .ThenInclude(c => c.Author)
                .Include(t => t.ActivityLogs.OrderByDescending(a => a.CreatedAt))
                .ThenInclude(a => a.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (taskItem == null)
            {
                return NotFound();
            }

            ViewBag.Members = await _context.Members.OrderBy(m => m.Name).ToListAsync();
            ViewBag.Columns = await _context.Columns
                .Where(c => c.BoardId == taskItem.Column.BoardId)
                .OrderBy(c => c.Position)
                .ToListAsync();

            // Si c'est une requête AJAX, retourner JSON
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new
                {
                    success = true,
                    task = new
                    {
                        id = taskItem.Id,
                        title = taskItem.Title,
                        description = taskItem.Description ?? "",
                        priority = taskItem.Priority.ToString(),
                        priorityValue = (int)taskItem.Priority,
                        dueDate = taskItem.DueDate?.ToString("yyyy-MM-dd"),
                        dueDateFormatted = taskItem.DueDate?.ToString("dd/MM/yyyy"),
                        assignedToId = taskItem.AssignedToId,
                        assignedToName = taskItem.AssignedTo?.Name ?? "Non assigné",
                        columnId = taskItem.ColumnId,
                        columnName = taskItem.Column.Name,
                        boardId = taskItem.Column.BoardId,
                        createdAt = taskItem.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
                        updatedAt = taskItem.UpdatedAt.ToString("dd/MM/yyyy HH:mm"),
                        comments = taskItem.Comments.Select(c => new
                        {
                            id = c.Id,
                            content = c.Content,
                            authorName = c.Author?.Name ?? "Inconnu",
                            createdAt = c.CreatedAt.ToString("dd/MM/yyyy HH:mm")
                        }).ToList(),
                        activityLogs = taskItem.ActivityLogs.Select(a => new
                        {
                            id = a.Id,
                            action = a.Action,
                            description = a.Description,
                            userName = a.User?.Name ?? "Inconnu",
                            createdAt = a.CreatedAt.ToString("dd/MM/yyyy HH:mm")
                        }).ToList()
                    },
                    members = await _context.Members.OrderBy(m => m.Name).Select(m => new { id = m.Id, name = m.Name }).ToListAsync(),
                    columns = await _context.Columns
                        .Where(c => c.BoardId == taskItem.Column.BoardId)
                        .OrderBy(c => c.Position)
                        .Select(c => new { id = c.Id, name = c.Name })
                        .ToListAsync()
                });
            }

            return View(taskItem);
        }

        // GET: Tasks/Create
        public async Task<IActionResult> Create(int columnId)
        {
            var column = await _context.Columns
                .Include(c => c.Board)
                .FirstOrDefaultAsync(c => c.Id == columnId);

            if (column == null)
            {
                return NotFound();
            }

            ViewBag.ColumnId = columnId;
            ViewBag.BoardId = column.BoardId;
            ViewBag.Members = new SelectList(await _context.Members.OrderBy(m => m.Name).ToListAsync(), "Id", "Name");

            return View();
        }

        // POST: Tasks/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Create")]
        public async Task<IActionResult> CreatePost()
        {
            try
            {
                // Récupérer les données depuis Request.Form directement
                var title = Request.Form["Title"].ToString();
                var description = Request.Form["Description"].ToString();
                var priorityStr = Request.Form["Priority"].ToString();
                var dueDateStr = Request.Form["DueDate"].ToString();
                var columnIdStr = Request.Form["ColumnId"].ToString();
                
                // Créer un nouveau TaskItem
                var taskItem = new TaskItem
                {
                    Title = title,
                    Description = string.IsNullOrWhiteSpace(description) ? null : description,
                    Priority = Enum.TryParse<Priority>(priorityStr, out var priority) ? priority : Priority.Medium,
                    DueDate = string.IsNullOrWhiteSpace(dueDateStr) ? null : DateTime.Parse(dueDateStr),
                    ColumnId = int.TryParse(columnIdStr, out var columnId) ? columnId : 0
                };
                
                // Validation
                if (string.IsNullOrWhiteSpace(taskItem.Title))
                {
                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        return Json(new { success = false, errors = new[] { "Le titre est requis." } });
                    }
                    ModelState.AddModelError("Title", "Le titre est requis.");
                }

                // Vérifier que ColumnId est fourni
                if (taskItem.ColumnId == 0)
                {
                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        return Json(new { success = false, errors = new[] { "La colonne (ColumnId) est requise. Valeur reçue: " + columnIdStr } });
                    }
                    ModelState.AddModelError("ColumnId", "La colonne est requise.");
                }

                // Vérifier que la colonne existe
                if (taskItem.ColumnId > 0)
                {
                    var columnExists = await _context.Columns.AnyAsync(c => c.Id == taskItem.ColumnId);
                    if (!columnExists)
                    {
                        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                        {
                            return Json(new { success = false, errors = new[] { "La colonne spécifiée n'existe pas." } });
                        }
                        ModelState.AddModelError("ColumnId", "La colonne spécifiée n'existe pas.");
                    }
                }

                // Si validation réussie, continuer
                if (taskItem.ColumnId > 0 && !string.IsNullOrWhiteSpace(taskItem.Title))
                {
                    taskItem.CreatedAt = DateTime.Now;
                    taskItem.UpdatedAt = DateTime.Now;

                    _context.Add(taskItem);
                    await _context.SaveChangesAsync();

                    // Créer un log d'activité
                    var currentUserId = GetCurrentUserId();
                    await CreateActivityLog(taskItem.Id, currentUserId, "Created", $"La tâche '{taskItem.Title}' a été créée");

                    // Charger la colonne pour obtenir le BoardId
                    var column = await _context.Columns.Include(c => c.Board).FirstOrDefaultAsync(c => c.Id == taskItem.ColumnId);
                    var boardId = column?.BoardId ?? 0;

                    // Si c'est une requête AJAX, retourner JSON
                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        return Json(new { success = true, boardId = boardId });
                    }

                    return RedirectToAction("Details", "Boards", new { id = boardId });
                }

                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                    if (!errors.Any())
                    {
                        errors.Add("Une erreur de validation s'est produite.");
                    }
                    return Json(new { success = false, errors = errors });
                }

                // Charger les données pour la vue de manière sécurisée
                var columnForView = await _context.Columns
                    .Include(c => c.Board)
                    .FirstOrDefaultAsync(c => c.Id == taskItem.ColumnId);
                
                var boardIdForView = columnForView?.BoardId ?? 0;
                var columns = await _context.Columns
                    .Where(c => c.BoardId == boardIdForView)
                    .OrderBy(c => c.Position)
                    .ToListAsync();
                
                var members = await _context.Members
                    .OrderBy(m => m.Name)
                    .ToListAsync();

                ViewBag.ColumnId = taskItem.ColumnId;
                ViewBag.BoardId = boardIdForView;
                ViewBag.Columns = new SelectList(columns, "Id", "Name", taskItem.ColumnId);
                ViewBag.Members = new SelectList(members, "Id", "Name", taskItem.AssignedToId);

                return View(taskItem);
            }
            catch (Exception ex)
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return Json(new { success = false, errors = new[] { $"Erreur serveur: {ex.Message}" } });
                }
                throw;
            }
        }

        // GET: Tasks/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var taskItem = await _context.TaskItems
                .Include(t => t.Column)
                .ThenInclude(c => c.Board)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (taskItem == null)
            {
                return NotFound();
            }

            // Charger les colonnes et membres de manière sécurisée
            var boardId = taskItem.Column?.BoardId ?? 0;
            var columns = await _context.Columns
                .Where(c => c.BoardId == boardId)
                .OrderBy(c => c.Position)
                .ToListAsync();

            var members = await _context.Members
                .OrderBy(m => m.Name)
                .ToListAsync();

            ViewBag.Columns = new SelectList(columns, "Id", "Name", taskItem.ColumnId);
            ViewBag.Members = new SelectList(members, "Id", "Name", taskItem.AssignedToId);

            return View(taskItem);
        }

        // POST: Tasks/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Description,Priority,DueDate,ColumnId,AssignedToId,CreatedAt")] TaskItem taskItem)
        {
            // Vérifier que la tâche existe
            var existingTask = await _context.TaskItems
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id);

            if (existingTask == null)
            {
                return NotFound();
            }

            // Si le binding échoue, récupérer depuis Request.Form
            if (string.IsNullOrWhiteSpace(taskItem.Title) && Request.Form.ContainsKey("Title"))
            {
                taskItem.Title = Request.Form["Title"].ToString();
            }

            if (taskItem.ColumnId == 0 && Request.Form.ContainsKey("ColumnId"))
            {
                int.TryParse(Request.Form["ColumnId"], out int columnId);
                taskItem.ColumnId = columnId;
            }

            // Validation
            if (string.IsNullOrWhiteSpace(taskItem.Title))
            {
                ModelState.AddModelError("Title", "Le titre est requis.");
            }

            if (taskItem.ColumnId == 0)
            {
                taskItem.ColumnId = existingTask.ColumnId; // Garder la colonne existante
            }

            // S'assurer que l'ID est correct
            taskItem.Id = id;
            if (taskItem.CreatedAt == default(DateTime))
            {
                taskItem.CreatedAt = existingTask.CreatedAt;
            }

            if (ModelState.IsValid || (!string.IsNullOrWhiteSpace(taskItem.Title) && taskItem.ColumnId > 0))
            {
                try
                {
                    var originalTask = existingTask;

                    taskItem.UpdatedAt = DateTime.Now;
                    _context.Update(taskItem);
                    await _context.SaveChangesAsync();

                    // Créer un log d'activité pour les changements
                    if (originalTask != null)
                    {
                        if (originalTask.ColumnId != taskItem.ColumnId)
                        {
                            var oldColumn = await _context.Columns.FindAsync(originalTask.ColumnId);
                            var newColumn = await _context.Columns.FindAsync(taskItem.ColumnId);
                            var currentUserId = GetCurrentUserId();
                            await CreateActivityLog(taskItem.Id, currentUserId, "Moved", 
                                $"La tâche a été déplacée de '{oldColumn?.Name}' vers '{newColumn?.Name}'");
                        }

                        if (originalTask.Title != taskItem.Title || 
                            originalTask.Description != taskItem.Description ||
                            originalTask.Priority != taskItem.Priority ||
                            originalTask.AssignedToId != taskItem.AssignedToId)
                        {
                            var currentUserId2 = GetCurrentUserId();
                            await CreateActivityLog(taskItem.Id, currentUserId2, "Updated", 
                                $"La tâche '{taskItem.Title}' a été modifiée");
                        }
                    }

                    var updatedTask = await _context.TaskItems
                        .Include(t => t.Column)
                        .FirstOrDefaultAsync(t => t.Id == id);
                    
                    if (updatedTask?.Column != null)
                    {
                        return RedirectToAction("Details", "Boards", new { id = updatedTask.Column.BoardId });
                    }
                    return RedirectToAction("Index", "Boards");
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TaskItemExists(taskItem.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (Exception ex)
                {
                    // Logger l'erreur
                    System.Diagnostics.Debug.WriteLine($"Erreur lors de la modification de la tâche: {ex.Message}");
                    ModelState.AddModelError("", $"Une erreur s'est produite: {ex.Message}");
                }
            }

            // En cas d'erreur de validation, recharger les données pour la vue
            var taskForView = await _context.TaskItems
                .Include(t => t.Column)
                .ThenInclude(c => c.Board)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (taskForView == null)
            {
                return NotFound();
            }

            var boardIdForView = taskForView.Column?.BoardId ?? 0;
            var columnsForView = await _context.Columns
                .Where(c => c.BoardId == boardIdForView)
                .OrderBy(c => c.Position)
                .ToListAsync();

            var membersForView = await _context.Members
                .OrderBy(m => m.Name)
                .ToListAsync();

            ViewBag.Columns = new SelectList(columnsForView, "Id", "Name", taskItem.ColumnId);
            ViewBag.Members = new SelectList(membersForView, "Id", "Name", taskItem.AssignedToId);

            return View(taskItem);
        }

        // POST: Tasks/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var taskItem = await _context.TaskItems
                .Include(t => t.Column)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (taskItem != null)
            {
                var boardId = taskItem.Column.BoardId;
                _context.TaskItems.Remove(taskItem);
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", "Boards", new { id = boardId });
            }

            return NotFound();
        }

        // POST: Tasks/MoveTask (AJAX)
        [HttpPost]
        [IgnoreAntiforgeryToken] // Désactiver pour les requêtes AJAX de drag & drop
        public async Task<IActionResult> MoveTask(int taskId, int columnId)
        {
            try
            {
                var task = await _context.TaskItems
                    .Include(t => t.Column)
                    .FirstOrDefaultAsync(t => t.Id == taskId);

                if (task == null)
                {
                    return Json(new { success = false, message = "Tâche introuvable" });
                }

                var oldColumnId = task.ColumnId;
                var oldColumn = await _context.Columns.FindAsync(oldColumnId);
                var newColumn = await _context.Columns.FindAsync(columnId);

                if (newColumn == null)
                {
                    return Json(new { success = false, message = "Colonne introuvable" });
                }

                // Vérifier que la nouvelle colonne appartient au même board
                if (oldColumn != null && oldColumn.BoardId != newColumn.BoardId)
                {
                    return Json(new { success = false, message = "Impossible de déplacer la tâche vers un autre tableau" });
                }

                task.ColumnId = columnId;
                task.UpdatedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                // Créer un log d'activité
                var currentUserId = GetCurrentUserId();
                await CreateActivityLog(taskId, currentUserId, "Moved", 
                    $"La tâche a été déplacée de '{oldColumn?.Name}' vers '{newColumn.Name}'");

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Erreur: {ex.Message}" });
            }
        }

        private bool TaskItemExists(int id)
        {
            return _context.TaskItems.Any(e => e.Id == id);
        }

        private async Task CreateActivityLog(int taskItemId, int userId, string action, string description)
        {
            var activityLog = new ActivityLog
            {
                TaskItemId = taskItemId,
                UserId = userId,
                Action = action,
                Description = description,
                CreatedAt = DateTime.Now
            };

            _context.ActivityLogs.Add(activityLog);
            await _context.SaveChangesAsync();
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
    }
}
