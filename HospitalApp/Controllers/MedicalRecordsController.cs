using HospitalApp.Data;
using HospitalApp.Models;
using HospitalApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using HospitalApp.Common;
using Microsoft.AspNetCore.Authorization;

namespace HospitalApp.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class MedicalRecordsController : Controller
{
    private const int PageSize = 5;
    private readonly ApplicationDbContext _context;

    public MedicalRecordsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /MedicalRecords?search=...&page=2
    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        page = Math.Max(1, page);
        var query = _context.MedicalRecords
            .Include(r => r.Patient)
            .Include(r => r.Doctor)
            .AsNoTracking()
            .OrderByDescending(r => r.VisitDate)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(r => r.Diagnosis.Contains(search)
                || r.Patient!.FullName.Contains(search)
                || r.Doctor!.FullName.Contains(search));
        }

        var totalRecords = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalRecords / (double)PageSize));
        page = Math.Min(page, totalPages);

        var records = await query
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return View(new MedicalRecordIndexViewModel
        {
            Records = records,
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

        var record = await GetRecordAsync(id.Value);
        return record == null ? NotFound() : View(record);
    }

    public IActionResult Create()
    {
        LoadSelections();
        return View(new MedicalRecord { VisitDate = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("PatientId,DoctorId,Diagnosis,Notes,VisitDate")] MedicalRecord record)
    {
        await ValidateRecordAsync(record);

        if (!ModelState.IsValid)
        {
            LoadSelections(record.PatientId, record.DoctorId);
            return View(record);
        }

        _context.MedicalRecords.Add(record);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var record = await _context.MedicalRecords.FindAsync(id);
        if (record == null)
        {
            return NotFound();
        }

        LoadSelections(record.PatientId, record.DoctorId);
        return View(record);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,PatientId,DoctorId,Diagnosis,Notes,VisitDate")] MedicalRecord record)
    {
        if (id != record.Id)
        {
            return NotFound();
        }

        await ValidateRecordAsync(record);

        if (!ModelState.IsValid)
        {
            LoadSelections(record.PatientId, record.DoctorId);
            return View(record);
        }

        try
        {
            _context.Update(record);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.MedicalRecords.AnyAsync(r => r.Id == record.Id))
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

        var record = await GetRecordAsync(id.Value);
        return record == null ? NotFound() : View(record);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var record = await _context.MedicalRecords.FindAsync(id);
        if (record == null)
        {
            return NotFound();
        }

        _context.MedicalRecords.Remove(record);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<MedicalRecord?> GetRecordAsync(int id)
    {
        return await _context.MedicalRecords
            .Include(r => r.Patient)
            .Include(r => r.Doctor)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    private void LoadSelections(int? patientId = null, int? doctorId = null)
    {
        ViewData["PatientId"] = new SelectList(
            _context.Patients.OrderBy(p => p.FullName), "Id", "FullName", patientId);
        ViewData["DoctorId"] = new SelectList(
            _context.Doctors.OrderBy(d => d.FullName), "Id", "FullName", doctorId);
    }

    private async Task ValidateRecordAsync(MedicalRecord record)
    {
        if (record.VisitDate.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(MedicalRecord.VisitDate), "Датата на картона не може да бъде в бъдещето.");
        }

        if (!await _context.Patients.AnyAsync(p => p.Id == record.PatientId))
        {
            ModelState.AddModelError(nameof(MedicalRecord.PatientId), "Изберете съществуващ пациент.");
        }

        if (!await _context.Doctors.AnyAsync(d => d.Id == record.DoctorId))
        {
            ModelState.AddModelError(nameof(MedicalRecord.DoctorId), "Изберете съществуващ лекар.");
        }
    }
}