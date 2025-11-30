using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data;
using TaskFlow.Models;
using Microsoft.AspNetCore.Authorization;

namespace TaskFlow.Controllers
{
    [Authorize]
    public class BoardsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BoardsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Boards
        public async Task<IActionResult> Index()
        {
            var boards = await _context.Boards
                .Include(b => b.Columns)
                .ThenInclude(c => c.Tasks)
                .OrderByDescending(b => b.UpdatedAt)
                .ToListAsync();

            return View(boards);
        }

        // GET: Boards/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var board = await _context.Boards
                .Include(b => b.Columns.OrderBy(c => c.Position))
                .ThenInclude(c => c.Tasks.OrderBy(t => t.CreatedAt))
                .ThenInclude(t => t.AssignedTo)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (board == null)
            {
                return NotFound();
            }

            return View(board);
        }

        // GET: Boards/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Boards/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Description,Color")] Board board)
        {
            if (ModelState.IsValid)
            {
                board.CreatedAt = DateTime.Now;
                board.UpdatedAt = DateTime.Now;

                _context.Add(board);
                await _context.SaveChangesAsync();

                // Créer les colonnes par défaut
                var defaultColumns = new List<Column>
                {
                    new Column { Name = "À faire", Position = 0, BoardId = board.Id },
                    new Column { Name = "En cours", Position = 1, BoardId = board.Id },
                    new Column { Name = "Terminé", Position = 2, BoardId = board.Id }
                };

                _context.Columns.AddRange(defaultColumns);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Details), new { id = board.Id });
            }
            return View(board);
        }

        // GET: Boards/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var board = await _context.Boards
                .Include(b => b.Columns.OrderBy(c => c.Position))
                .FirstOrDefaultAsync(b => b.Id == id);

            if (board == null)
            {
                return NotFound();
            }

            return View(board);
        }

        // POST: Boards/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,Color,CreatedAt")] Board board)
        {
            if (id != board.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    board.UpdatedAt = DateTime.Now;
                    _context.Update(board);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BoardExists(board.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Details), new { id = board.Id });
            }
            return View(board);
        }

        // GET: Boards/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var board = await _context.Boards
                .FirstOrDefaultAsync(m => m.Id == id);

            if (board == null)
            {
                return NotFound();
            }

            return View(board);
        }

        // POST: Boards/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var board = await _context.Boards.FindAsync(id);
            if (board != null)
            {
                _context.Boards.Remove(board);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private bool BoardExists(int id)
        {
            return _context.Boards.Any(e => e.Id == id);
        }

        // POST: Boards/AddColumn
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddColumn(int boardId, string columnName)
        {
            var board = await _context.Boards
                .Include(b => b.Columns)
                .FirstOrDefaultAsync(b => b.Id == boardId);

            if (board == null)
            {
                return NotFound();
            }

            var maxPosition = board.Columns.Any() ? board.Columns.Max(c => c.Position) : -1;

            var column = new Column
            {
                Name = columnName,
                Position = maxPosition + 1,
                BoardId = boardId
            };

            _context.Columns.Add(column);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Edit), new { id = boardId });
        }

        // POST: Boards/DeleteColumn/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteColumn(int columnId, int boardId)
        {
            var column = await _context.Columns.FindAsync(columnId);
            if (column != null)
            {
                _context.Columns.Remove(column);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Edit), new { id = boardId });
        }

        // POST: Boards/UpdateColumnOrder
        [HttpPost]
        public async Task<IActionResult> UpdateColumnOrder([FromBody] List<ColumnOrder> columnOrders)
        {
            foreach (var order in columnOrders)
            {
                var column = await _context.Columns.FindAsync(order.ColumnId);
                if (column != null)
                {
                    column.Position = order.Position;
                }
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
    }

    public class ColumnOrder
    {
        public int ColumnId { get; set; }
        public int Position { get; set; }
    }
}
