using HospitalApp.Common;
using HospitalApp.Data;
using HospitalApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HospitalApp.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = RoleNames.Administrator)]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: /Admin/Dashboard
    public async Task<IActionResult> Index()
    {
        var model = new AdminDashboardViewModel
        {
            DepartmentsCount = await _context.Departments.CountAsync(),
            DoctorsCount = await _context.Doctors.CountAsync(),
            PatientsCount = await _context.Patients.CountAsync(),
            MedicalRecordsCount = await _context.MedicalRecords.CountAsync(),
            UpcomingAppointmentsCount = await _context.Appointments.CountAsync(a => a.Date >= DateTime.Today),
            UsersCount = await _userManager.Users.CountAsync()
        };

        return View(model);
    }

    // GET: /Admin/Dashboard/Users
    public async Task<IActionResult> Users()
    {
        var currentUserId = _userManager.GetUserId(User);
        var admins = await _userManager.GetUsersInRoleAsync(RoleNames.Administrator);
        var adminIds = admins.Select(a => a.Id).ToHashSet();

        var users = await _userManager.Users
            .OrderBy(u => u.Email)
            .Select(u => new { u.Id, u.Email, u.FullName })
            .ToListAsync();

        var model = users
            .Select(u => new UserRoleViewModel
            {
                Id = u.Id,
                Email = u.Email ?? string.Empty,
                FullName = u.FullName,
                IsAdmin = adminIds.Contains(u.Id),
                IsCurrentUser = u.Id == currentUserId
            })
            .ToList();

        return View(model);
    }

    // POST: /Admin/Dashboard/ToggleAdmin/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAdmin(string id)
    {
        if (id == _userManager.GetUserId(User))
        {
            TempData["AdminError"] = "Не можете да премахнете собствените си администраторски права.";
            return RedirectToAction(nameof(Users));
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        if (await _userManager.IsInRoleAsync(user, RoleNames.Administrator))
        {
            await _userManager.RemoveFromRoleAsync(user, RoleNames.Administrator);

            if (!await _userManager.IsInRoleAsync(user, RoleNames.User))
            {
                await _userManager.AddToRoleAsync(user, RoleNames.User);
            }

            TempData["AdminSuccess"] = $"{user.Email} вече е обикновен потребител.";
        }
        else
        {
            await _userManager.AddToRoleAsync(user, RoleNames.Administrator);
            TempData["AdminSuccess"] = $"{user.Email} вече е администратор.";
        }

        return RedirectToAction(nameof(Users));
    }
}