using EmployeePortal.Data;
using EmployeePortal.Models;
using EmployeePortal.Data;
using EmployeePortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EmployeePortal.Web.Controllers
{
    [Authorize]
    public class EmployeesController : Controller
    {
        private readonly AppDbContext _context;

        public EmployeesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Employees
        public async Task<IActionResult> Index()
        {
            var employees = await _context.Employees
                .Include(e => e.Department)
                .AsNoTracking()
                .OrderBy(e => e.EmpCode)
                .ToListAsync();

            return View(employees);
        }

        // GET: Employees/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var employee = await _context.Employees
                .Include(e => e.Department)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (employee == null) return NotFound();

            return View(employee);
        }

        // GET: Employees/Create
        [Authorize(Policy = "RequireHRorAdmin")]
        public IActionResult Create()
        {
            ViewData["DepartmentId"] = new SelectList(_context.Departments.AsNoTracking(), "Id", "Name");
            return View();
        }

        // POST: Employees/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "RequireHRorAdmin")]
        public async Task<IActionResult> Create([Bind("Id,EmpCode,FullName,Email,DateOfJoining,DepartmentId,Manager,Salary")] Employee employee)
        {
            if (ModelState.IsValid)
            {
                // Check for duplicate employee code
                if (await _context.Employees.AnyAsync(e => e.EmpCode == employee.EmpCode))
                {
                    ModelState.AddModelError("EmpCode", "Employee code already exists. Please use a unique code.");
                }
                // Check for duplicate email if provided
                else if (!string.IsNullOrEmpty(employee.Email) &&
                         await _context.Employees.AnyAsync(e => e.Email == employee.Email))
                {
                    ModelState.AddModelError("Email", "Email address already exists. Please use a different email.");
                }
                else
                {
                    // Set default values
                    if (employee.DateOfJoining == default(DateTime))
                    {
                        employee.DateOfJoining = DateTime.Today;
                    }

                    _context.Add(employee);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"Employee '{employee.FullName}' created successfully!";
                    return RedirectToAction(nameof(Index));
                }
            }

            // Repopulate dropdown if validation fails
            ViewData["DepartmentId"] = new SelectList(_context.Departments.AsNoTracking(), "Id", "Name", employee.DepartmentId);
            return View(employee);
        }

        // GET: Employees/Edit/5
        [Authorize(Policy = "RequireHRorAdmin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var employee = await _context.Employees.FindAsync(id);
            if (employee == null) return NotFound();

            ViewData["DepartmentId"] = new SelectList(_context.Departments.AsNoTracking(), "Id", "Name", employee.DepartmentId);
            return View(employee);
        }

        // POST: Employees/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "RequireHRorAdmin")]
        public async Task<IActionResult> Edit(int id, [Bind("Id,EmpCode,FullName,Email,DateOfJoining,DepartmentId,Manager,Salary,ApplicationUserId")] Employee employee)
        {
            if (id != employee.Id) return NotFound();

            if (ModelState.IsValid)
            {
                // Check for duplicate employee code (excluding current employee)
                if (await _context.Employees.AnyAsync(e => e.EmpCode == employee.EmpCode && e.Id != employee.Id))
                {
                    ModelState.AddModelError("EmpCode", "Employee code already exists. Please use a unique code.");
                }
                // Check for duplicate email (excluding current employee)
                else if (!string.IsNullOrEmpty(employee.Email) &&
                         await _context.Employees.AnyAsync(e => e.Email == employee.Email && e.Id != employee.Id))
                {
                    ModelState.AddModelError("Email", "Email address already exists. Please use a different email.");
                }
                else
                {
                    try
                    {
                        _context.Update(employee);
                        await _context.SaveChangesAsync();

                        TempData["SuccessMessage"] = $"Employee '{employee.FullName}' updated successfully!";
                        return RedirectToAction(nameof(Index));
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        if (!EmployeeExists(employee.Id))
                        {
                            return NotFound();
                        }
                        else
                        {
                            TempData["ErrorMessage"] = "The employee was modified by another user. Please try again.";
                            throw;
                        }
                    }
                }
            }

            ViewData["DepartmentId"] = new SelectList(_context.Departments.AsNoTracking(), "Id", "Name", employee.DepartmentId);
            return View(employee);
        }

        // GET: Employees/Delete/5
        [Authorize(Policy = "RequireAdmin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var employee = await _context.Employees
                .Include(e => e.Department)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (employee == null) return NotFound();

            // Check if employee has leave requests
            var hasLeaveRequests = await _context.LeaveRequests.AnyAsync(lr => lr.EmployeeId == id);
            ViewData["HasLeaveRequests"] = hasLeaveRequests;

            return View(employee);
        }

        // POST: Employees/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var employee = await _context.Employees.FindAsync(id);
                if (employee != null)
                {
                    // Optional: Delete related leave requests first
                    var leaveRequests = await _context.LeaveRequests.Where(lr => lr.EmployeeId == id).ToListAsync();
                    if (leaveRequests.Any())
                    {
                        _context.LeaveRequests.RemoveRange(leaveRequests);
                    }

                    _context.Employees.Remove(employee);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"Employee '{employee.FullName}' deleted successfully!";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Unable to delete employee. Please ensure no related records exist.";
                // Log the exception in a real application
            }

            return RedirectToAction(nameof(Index));
        }

        // Helper method to check if employee exists
        private bool EmployeeExists(int id)
        {
            return _context.Employees.Any(e => e.Id == id);
        }

        // GET: Employees/Search
        public async Task<IActionResult> Search(string searchTerm, int? departmentId)
        {
            var query = _context.Employees.Include(e => e.Department).AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(e => e.FullName.Contains(searchTerm) ||
                                        e.EmpCode.Contains(searchTerm) ||
                                        (e.Email != null && e.Email.Contains(searchTerm)));
            }

            if (departmentId.HasValue)
            {
                query = query.Where(e => e.DepartmentId == departmentId.Value);
            }

            var employees = await query.AsNoTracking().OrderBy(e => e.EmpCode).ToListAsync();

            ViewData["SearchTerm"] = searchTerm;
            ViewData["DepartmentId"] = new SelectList(_context.Departments.AsNoTracking(), "Id", "Name", departmentId);

            return View("Index", employees);
        }
    }
}