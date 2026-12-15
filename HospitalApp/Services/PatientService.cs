using HospitalApp.Common;
using HospitalApp.Data;
using HospitalApp.Models;
using HospitalApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HospitalApp.Services;

public class PatientService : IPatientService
{
    private readonly ApplicationDbContext _context;

    public PatientService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PatientIndexViewModel> GetPagedAsync(string? search, int page, int pageSize)
    {
        var query = _context.Patients.AsNoTracking();
        search = search?.Trim();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(p => p.FullName.Contains(search) || p.Email.Contains(search));
        }

        var totalItems = await query.CountAsync();
        var (currentPage, totalPages) = Paging.Calculate(page, totalItems, pageSize);

        var patients = await query
            .OrderBy(p => p.FullName)
            .Skip((currentPage - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PatientIndexViewModel
        {
            Patients = patients,
            Search = search,
            CurrentPage = currentPage,
            TotalPages = totalPages
        };
    }

    public async Task<Patient?> GetByIdAsync(int id)
    {
        return await _context.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Patient?> GetWithRecordsAsync(int id)
    {
        return await _context.Patients
            .Include(p => p.MedicalRecords)
            .ThenInclude(r => r.Doctor)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<IReadOnlyList<ValidationError>> ValidateAsync(Patient patient)
    {
        var errors = new List<ValidationError>();

        if (patient.BirthDate.Date > DateTime.Today)
        {
            errors.Add(new ValidationError(nameof(Patient.BirthDate), "Датата на раждане не може да бъде в бъдещето."));
        }

        var emailExists = await _context.Patients
            .AnyAsync(p => p.Email == patient.Email && p.Id != patient.Id);

        if (emailExists)
        {
            errors.Add(new ValidationError(nameof(Patient.Email), "Вече има пациент с този имейл."));
        }

        return errors;
    }

    public async Task CreateAsync(Patient patient)
    {
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(Patient patient)
    {
        if (!await _context.Patients.AnyAsync(p => p.Id == patient.Id))
        {
            return false;
        }

        _context.Patients.Update(patient);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<DeleteResult> DeleteAsync(int id)
    {
        var patient = await _context.Patients
            .Include(p => p.MedicalRecords)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (patient == null)
        {
            return DeleteResult.NotFound;
        }

        if (patient.MedicalRecords.Count > 0)
        {
            return DeleteResult.HasDependencies;
        }

        _context.Patients.Remove(patient);
        await _context.SaveChangesAsync();
        return DeleteResult.Deleted;
    }
}