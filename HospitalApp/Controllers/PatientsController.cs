using HospitalApp.Common;
using HospitalApp.Models;
using HospitalApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalApp.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class PatientsController : Controller
{
    private const int PageSize = 5;
    private readonly IPatientService _patientService;

    public PatientsController(IPatientService patientService)
    {
        _patientService = patientService;
    }

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var model = await _patientService.GetPagedAsync(search, page, PageSize);
        return View(model);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var patient = await _patientService.GetWithRecordsAsync(id.Value);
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
        await AddValidationErrorsAsync(patient);

        if (!ModelState.IsValid)
        {
            return View(patient);
        }

        await _patientService.CreateAsync(patient);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var patient = await _patientService.GetByIdAsync(id.Value);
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

        await AddValidationErrorsAsync(patient);

        if (!ModelState.IsValid)
        {
            return View(patient);
        }

        var updated = await _patientService.UpdateAsync(patient);
        return updated ? RedirectToAction(nameof(Index)) : NotFound();
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var patient = await _patientService.GetByIdAsync(id.Value);
        return patient == null ? NotFound() : View(patient);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _patientService.DeleteAsync(id);

        if (result == DeleteResult.NotFound)
        {
            return NotFound();
        }

        if (result == DeleteResult.HasDependencies)
        {
            ModelState.AddModelError(string.Empty, "Пациент с медицинска история не може да бъде изтрит.");
            var patient = await _patientService.GetByIdAsync(id);
            return View("Delete", patient);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task AddValidationErrorsAsync(Patient patient)
    {
        foreach (var error in await _patientService.ValidateAsync(patient))
        {
            ModelState.AddModelError(error.Field, error.Message);
        }
    }
}