using HospitalApp.Data;
using HospitalApp.Models;
using HospitalApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HospitalApp.Common;
using Microsoft.AspNetCore.Authorization;

namespace HospitalApp.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class PatientsController : Controller
{
    private const int PageSize = 5;
    private readonly ApplicationDbContext _context;

    public PatientsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /Patients?search=...&page=2
    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        page = Math.Max(1, page);
        var query = _context.Patients
            .AsNoTracking()
            .OrderBy(p => p.FullName)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(p => p.FullName.Contains(search) || p.Email.Contains(search));
        }

        var totalPatients = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalPatients / (double)PageSize));
        page = Math.Min(page, totalPages);

        var patients = await query
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return View(new PatientIndexViewModel
        {
            Patients = patients,
            Search = search,
            CurrentPage = page,
            TotalPages = totalPages
        });
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var patient = await _context.Patients
            .Include(p => p.MedicalRecords)
            .ThenInclude(r => r.Doctor)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        return patient == null ? NotFound() : View(patient);
    }

    public IActionResult Create()
    {
        return View(new Patient { BirthDate = DateTime.Today.AddYears(-30) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("FullName,Email,Phone,BirthDate,Address")] Patient patient)
    {
        await ValidatePatientAsync(patient);

        if (!ModelState.IsValid)
        {
            return View(patient);
        }

        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var patient = await _context.Patients.FindAsync(id);
        return patient == null ? NotFound() : View(patient);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,Email,Phone,BirthDate,Address")] Patient patient)
    {
        if (id != patient.Id)
        {
            return NotFound();
        }

        await ValidatePatientAsync(patient);

        if (!ModelState.IsValid)
        {
            return View(patient);
        }

        try
        {
            _context.Update(patient);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Patients.AnyAsync(p => p.Id == patient.Id))
            {
                return NotFound();
            }

            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var patient = await _context.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        return patient == null ? NotFound() : View(patient);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var patient = await _context.Patients
            .Include(p => p.MedicalRecords)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (patient == null)
        {
            return NotFound();
        }

        if (patient.MedicalRecords.Any())
        {
            ModelState.AddModelError(string.Empty, "Пациент с медицинска история не може да бъде изтрит.");
            return View("Delete", patient);
        }

        _context.Patients.Remove(patient);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidatePatientAsync(Patient patient)
    {
        if (patient.BirthDate.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(Patient.BirthDate), "Датата на раждане не може да бъде в бъдещето.");
        }

        var emailExists = await _context.Patients
            .AnyAsync(p => p.Email == patient.Email && p.Id != patient.Id);

        if (emailExists)
        {
            ModelState.AddModelError(nameof(Patient.Email), "Вече има пациент с този имейл.");
        }
    }
}