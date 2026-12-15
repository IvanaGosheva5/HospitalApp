using HospitalApp.Common;
using HospitalApp.Models;
using HospitalApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HospitalApp.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class MedicalRecordsController : Controller
{
    private const int PageSize = 5;
    private readonly IMedicalRecordService _recordService;

    public MedicalRecordsController(IMedicalRecordService recordService)
    {
        _recordService = recordService;
    }

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var model = await _recordService.GetPagedAsync(search, page, PageSize);
        return View(model);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var record = await _recordService.GetDetailsAsync(id.Value);
        return record == null ? NotFound() : View(record);
    }

    public async Task<IActionResult> Create()
    {
        await LoadSelectionsAsync();
        return View(new MedicalRecord { VisitDate = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("PatientId,DoctorId,Diagnosis,Notes,VisitDate")] MedicalRecord record)
    {
        await AddValidationErrorsAsync(record);

        if (!ModelState.IsValid)
        {
            await LoadSelectionsAsync(record.PatientId, record.DoctorId);
            return View(record);
        }

        await _recordService.CreateAsync(record);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var record = await _recordService.GetByIdAsync(id.Value);
        if (record == null)
        {
            return NotFound();
        }

        await LoadSelectionsAsync(record.PatientId, record.DoctorId);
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

        await AddValidationErrorsAsync(record);

        if (!ModelState.IsValid)
        {
            await LoadSelectionsAsync(record.PatientId, record.DoctorId);
            return View(record);
        }

        var updated = await _recordService.UpdateAsync(record);
        return updated ? RedirectToAction(nameof(Index)) : NotFound();
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var record = await _recordService.GetDetailsAsync(id.Value);
        return record == null ? NotFound() : View(record);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _recordService.DeleteAsync(id);
        return result == DeleteResult.NotFound ? NotFound() : RedirectToAction(nameof(Index));
    }

    private async Task LoadSelectionsAsync(int? patientId = null, int? doctorId = null)
    {
        ViewData["PatientId"] = new SelectList(
            await _recordService.GetPatientsForSelectAsync(), "Id", "FullName", patientId);
        ViewData["DoctorId"] = new SelectList(
            await _recordService.GetDoctorsForSelectAsync(), "Id", "FullName", doctorId);
    }

    private async Task AddValidationErrorsAsync(MedicalRecord record)
    {
        foreach (var error in await _recordService.ValidateAsync(record))
        {
            ModelState.AddModelError(error.Field, error.Message);
        }
    }
}