using EmployeePortal.Data;
using EmployeePortal.Models;
using EmployeePortal.Data;
using EmployeePortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmployeePortal.Controllers
{
    [Authorize] // All actions require authentication
    public class DepartmentsController : Controller
    {
        private readonly AppDbContext _context;

        // Dependency injection of database context
        public DepartmentsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Departments - List all departments
        public async Task<IActionResult> Index()
        {
            var departments = await _context.Departments
                .Include(d => d.Employees) // Load related employees
                .AsNoTracking() // Read-only query for better performance
                .ToListAsync();

            return View(departments);
        }

        // GET: Departments/Details/5 - Show specific department
        public async Task<IActionResult> Details(int? id)
        {
            // Validate input parameter
            if (id == null) return NotFound();

            var department = await _context.Departments
                .Include(d => d.Employees) // Include related data
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (department == null) return NotFound();

            return View(department);
        }

        // GET: Departments/Create - Show create form
        [Authorize(Policy = "RequireHRorAdmin")] // Only HR/Admin can create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Departments/Create - Process create form
        [HttpPost]
        [ValidateAntiForgeryToken] // CSRF protection
        [Authorize(Policy = "RequireHRorAdmin")]
        public async Task<IActionResult> Create([Bind("Id,Name,Description")] Department department)
        {
            if (ModelState.IsValid)
            {
                _context.Add(department);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Department created successfully!";
                return RedirectToAction(nameof(Index));
            }
            return View(department);
        }

        // GET: Departments/Edit/5 - Show edit form
        [Authorize(Policy = "RequireHRorAdmin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var department = await _context.Departments.FindAsync(id);
            if (department == null) return NotFound();

            return View(department);
        }

        // POST: Departments/Edit/5 - Process edit form
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "RequireHRorAdmin")]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description")] Department department)
        {
            if (id != department.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(department);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Department updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!DepartmentExists(department.Id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(department);
        }

        // GET: Departments/Delete/5 - Show delete confirmation
        [Authorize(Policy = "RequireAdmin")] // Only Admin can delete
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var department = await _context.Departments
                .Include(d => d.Employees)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (department == null) return NotFound();

            return View(department);
        }

        // POST: Departments/Delete/5 - Process deletion
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var department = await _context.Departments.FindAsync(id);
            if (department != null)
            {
                _context.Departments.Remove(department);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Department deleted successfully!";
            }

            return RedirectToAction(nameof(Index));
        }

        // Helper method to check if department exists
        private bool DepartmentExists(int id)
        {
            return _context.Departments.Any(e => e.Id == id);
        }
    }
}