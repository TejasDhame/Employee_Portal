using EmployeePortal.Data;
using EmployeePortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EmployeePortal.Web.Controllers
{
    [Authorize]
    public class LeaveRequestsController : Controller
    {
        private readonly AppDbContext _context;

        public LeaveRequestsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: LeaveRequests
        public async Task<IActionResult> Index(string status = "")
        {
            var query = _context.LeaveRequests
                .Include(l => l.Employee)
                .ThenInclude(e => e.Department)
                .AsQueryable();

            // Filter by status if provided
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<LeaveStatus>(status, out var leaveStatus))
            {
                query = query.Where(l => l.Status == leaveStatus);
            }

            // Show only user's requests if not HR/Admin
            if (!User.IsInRole("Admin") && !User.IsInRole("HR"))
            {
                var userEmail = User.Identity?.Name;
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                query = query.Where(l => l.Employee.Email == userEmail ||
                                         l.Employee.ApplicationUserId == userId);
            }

            var leaveRequests = await query
                .OrderByDescending(l => l.RequestedOn)
                .AsNoTracking()
                .ToListAsync();

            ViewData["StatusFilter"] = status;
            ViewData["IsHROrAdmin"] = User.IsInRole("Admin") || User.IsInRole("HR");

            return View(leaveRequests);
        }

        // GET: LeaveRequests/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var leaveRequest = await _context.LeaveRequests
                .Include(l => l.Employee)
                .ThenInclude(e => e.Department)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (leaveRequest == null) return NotFound();

            // Check if user can view this leave request
            if (!User.IsInRole("Admin") && !User.IsInRole("HR"))
            {
                var userEmail = User.Identity?.Name;
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (leaveRequest.Employee.Email != userEmail &&
                    leaveRequest.Employee.ApplicationUserId != userId)
                {
                    return Forbid();
                }
            }

            return View(leaveRequest);
        }

        // GET: LeaveRequests/Create
        public IActionResult Create()
        {
            var employees = _context.Employees.AsNoTracking().OrderBy(e => e.FullName).ToList();

            if (!User.IsInRole("Admin") && !User.IsInRole("HR"))
            {
                var userEmail = User.Identity?.Name;
                var currentEmployee = employees.FirstOrDefault(e => e.Email == userEmail);

                if (currentEmployee != null)
                {
                    ViewData["EmployeeId"] = new SelectList(new[] { currentEmployee }, "Id", "FullName", currentEmployee.Id);
                    ViewData["IsCurrentUserEmployee"] = true;
                }
                else
                {
                    ViewData["EmployeeId"] = new SelectList(employees, "Id", "FullName");
                    ViewData["IsCurrentUserEmployee"] = false;
                }
            }
            else
            {
                ViewData["EmployeeId"] = new SelectList(employees, "Id", "FullName");
                ViewData["IsCurrentUserEmployee"] = false;
            }

            var model = new LeaveRequest
            {
                StartDate = DateTime.Today.AddDays(1),
                EndDate = DateTime.Today.AddDays(1)
            };

            return View(model);
        }

        // POST: LeaveRequests/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,EmployeeId,StartDate,EndDate,Reason")] LeaveRequest leaveRequest)
        {
            if (ModelState.IsValid)
            {
                var validationResult = await ValidateLeaveRequest(leaveRequest);
                if (!validationResult.IsValid)
                {
                    foreach (var error in validationResult.Errors)
                    {
                        ModelState.AddModelError(error.Key, error.Value);
                    }
                }
                else
                {
                    leaveRequest.Status = LeaveStatus.Pending;
                    leaveRequest.RequestedOn = DateTime.UtcNow;

                    _context.Add(leaveRequest);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Leave request submitted successfully!";
                    return RedirectToAction(nameof(Index));
                }
            }

            var employees = await _context.Employees.AsNoTracking().OrderBy(e => e.FullName).ToListAsync();
            ViewData["EmployeeId"] = new SelectList(employees, "Id", "FullName", leaveRequest.EmployeeId);

            return View(leaveRequest);
        }

        // GET: LeaveRequests/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var leaveRequest = await _context.LeaveRequests
                .Include(l => l.Employee)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (leaveRequest == null) return NotFound();

            if (leaveRequest.Status != LeaveStatus.Pending)
            {
                TempData["ErrorMessage"] = "Only pending leave requests can be edited.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (!User.IsInRole("Admin") && !User.IsInRole("HR"))
            {
                var userEmail = User.Identity?.Name;
                if (leaveRequest.Employee.Email != userEmail)
                {
                    return Forbid();
                }
            }

            ViewData["EmployeeId"] = new SelectList(_context.Employees.AsNoTracking(), "Id", "FullName", leaveRequest.EmployeeId);
            return View(leaveRequest);
        }

        // POST: LeaveRequests/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,EmployeeId,StartDate,EndDate,Reason")] LeaveRequest leaveRequest)
        {
            if (id != leaveRequest.Id) return NotFound();

            if (ModelState.IsValid)
            {
                var validationResult = await ValidateLeaveRequest(leaveRequest, id);
                if (!validationResult.IsValid)
                {
                    foreach (var error in validationResult.Errors)
                    {
                        ModelState.AddModelError(error.Key, error.Value);
                    }
                }
                else
                {
                    try
                    {
                        var existingRequest = await _context.LeaveRequests.FindAsync(id);
                        if (existingRequest == null) return NotFound();

                        existingRequest.StartDate = leaveRequest.StartDate;
                        existingRequest.EndDate = leaveRequest.EndDate;
                        existingRequest.Reason = leaveRequest.Reason;

                        existingRequest.Status = LeaveStatus.Pending;
                        existingRequest.ReviewedBy = null;

                        _context.Update(existingRequest);
                        await _context.SaveChangesAsync();

                        TempData["SuccessMessage"] = "Leave request updated successfully!";
                        return RedirectToAction(nameof(Index));
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        if (!LeaveRequestExists(leaveRequest.Id))
                        {
                            return NotFound();
                        }
                        else
                        {
                            throw;
                        }
                    }
                }
            }

            ViewData["EmployeeId"] = new SelectList(_context.Employees.AsNoTracking(), "Id", "FullName", leaveRequest.EmployeeId);
            return View(leaveRequest);
        }

        // GET: LeaveRequests/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var leaveRequest = await _context.LeaveRequests
                .Include(l => l.Employee)
                .ThenInclude(e => e.Department)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (leaveRequest == null) return NotFound();

            if (!User.IsInRole("Admin") && !User.IsInRole("HR"))
            {
                var userEmail = User.Identity?.Name;
                if (leaveRequest.Employee.Email != userEmail)
                {
                    return Forbid();
                }
            }

            return View(leaveRequest);
        }

        // POST: LeaveRequests/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var leaveRequest = await _context.LeaveRequests.FindAsync(id);
            if (leaveRequest != null)
            {
                _context.LeaveRequests.Remove(leaveRequest);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Leave request deleted successfully!";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: LeaveRequests/Review/5
        [Authorize(Policy = "RequireHRorAdmin")]
        public async Task<IActionResult> Review(int? id)
        {
            if (id == null) return NotFound();

            var leaveRequest = await _context.LeaveRequests
                .Include(l => l.Employee)
                .ThenInclude(e => e.Department)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (leaveRequest == null) return NotFound();

            return View(leaveRequest);
        }

        // POST: LeaveRequests/Approve/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "RequireHRorAdmin")]
        public async Task<IActionResult> Approve(int id)
        {
            var leaveRequest = await _context.LeaveRequests.FindAsync(id);
            if (leaveRequest == null) return NotFound();

            leaveRequest.Status = LeaveStatus.Approved;
            leaveRequest.ReviewedBy = User.Identity?.Name;

            _context.Update(leaveRequest);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Leave request approved successfully!";
            return RedirectToAction(nameof(Index));
        }

        // POST: LeaveRequests/Reject/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "RequireHRorAdmin")]
        public async Task<IActionResult> Reject(int id)
        {
            var leaveRequest = await _context.LeaveRequests.FindAsync(id);
            if (leaveRequest == null) return NotFound();

            leaveRequest.Status = LeaveStatus.Rejected;
            leaveRequest.ReviewedBy = User.Identity?.Name;

            _context.Update(leaveRequest);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Leave request rejected successfully!";
            return RedirectToAction(nameof(Index));
        }

        // Helper method to validate leave requests
        private async Task<LeaveValidationResult> ValidateLeaveRequest(LeaveRequest leaveRequest, int? excludeId = null)
        {
            var result = new LeaveValidationResult();

            if (leaveRequest.EndDate < leaveRequest.StartDate)
            {
                result.AddError("EndDate", "End date cannot be before start date.");
            }

            if (leaveRequest.StartDate < DateTime.Today)
            {
                result.AddError("StartDate", "Start date cannot be in the past.");
            }

            var overlappingRequests = await _context.LeaveRequests
                .Where(l => l.EmployeeId == leaveRequest.EmployeeId &&
                           l.Status == LeaveStatus.Approved &&
                           (excludeId == null || l.Id != excludeId) &&
                           ((l.StartDate <= leaveRequest.EndDate && l.EndDate >= leaveRequest.StartDate)))
                .AsNoTracking()
                .ToListAsync();

            if (overlappingRequests.Any())
            {
                result.AddError("", "You already have approved leave during this period.");
            }

            var leaveDuration = (leaveRequest.EndDate - leaveRequest.StartDate).Days + 1;
            if (leaveDuration > 30)
            {
                result.AddError("EndDate", "Leave duration cannot exceed 30 days.");
            }

            var advanceNotice = (leaveRequest.StartDate - DateTime.Today).Days;
            if (advanceNotice < 2)
            {
                result.AddError("StartDate", "Leave must be requested at least 2 days in advance.");
            }

            return result;
        }

        private bool LeaveRequestExists(int id)
        {
            return _context.LeaveRequests.Any(e => e.Id == id);
        }
    }

    // Custom validation result class (renamed to avoid conflict)
    public class LeaveValidationResult
    {
        public bool IsValid => !Errors.Any();
        public Dictionary<string, string> Errors { get; } = new();

        public void AddError(string key, string message)
        {
            Errors[key] = message;
        }
    }
}
