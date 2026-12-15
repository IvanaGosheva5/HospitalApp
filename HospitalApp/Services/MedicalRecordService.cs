using HospitalApp.Common;
using HospitalApp.Data;
using HospitalApp.Models;
using HospitalApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HospitalApp.Services;

public class MedicalRecordService : IMedicalRecordService
{
    private readonly ApplicationDbContext _context;

    public MedicalRecordService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<MedicalRecordIndexViewModel> GetPagedAsync(string? search, int page, int pageSize)
    {
        var query = _context.MedicalRecords
            .Include(r => r.Patient)
            .Include(r => r.Doctor)
            .AsNoTracking();

        search = search?.Trim();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(r => r.Diagnosis.Contains(search)
                || r.Patient!.FullName.Contains(search)
                || r.Doctor!.FullName.Contains(search));
        }

        var totalItems = await query.CountAsync();
        var (currentPage, totalPages) = Paging.Calculate(page, totalItems, pageSize);

        var records = await query
            .OrderByDescending(r => r.VisitDate)
            .Skip((currentPage - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new MedicalRecordIndexViewModel
        {
            Records = records,
            Search = search,
            CurrentPage = currentPage,
            TotalPages = totalPages
        };
    }

    public async Task<MedicalRecord?> GetDetailsAsync(int id)
    {
        return await _context.MedicalRecords
            .Include(r => r.Patient)
            .Include(r => r.Doctor)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<MedicalRecord?> GetByIdAsync(int id)
    {
        return await _context.MedicalRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<IReadOnlyList<ValidationError>> ValidateAsync(MedicalRecord record)
    {
        var errors = new List<ValidationError>();

        if (record.VisitDate.Date > DateTime.Today)
        {
            errors.Add(new ValidationError(nameof(MedicalRecord.VisitDate), "Датата на картона не може да бъде в бъдещето."));
        }

        if (!await _context.Patients.AnyAsync(p => p.Id == record.PatientId))
        {
            errors.Add(new ValidationError(nameof(MedicalRecord.PatientId), "Изберете съществуващ пациент."));
        }

        if (!await _context.Doctors.AnyAsync(d => d.Id == record.DoctorId))
        {
            errors.Add(new ValidationError(nameof(MedicalRecord.DoctorId), "Изберете съществуващ лекар."));
        }

        return errors;
    }

    public async Task CreateAsync(MedicalRecord record)
    {
        _context.MedicalRecords.Add(record);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(MedicalRecord record)
    {
        if (!await _context.MedicalRecords.AnyAsync(r => r.Id == record.Id))
        {
            return false;
        }

        _context.MedicalRecords.Update(record);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<DeleteResult> DeleteAsync(int id)
    {
        var record = await _context.MedicalRecords.FindAsync(id);
        if (record == null)
        {
            return DeleteResult.NotFound;
        }

        _context.MedicalRecords.Remove(record);
        await _context.SaveChangesAsync();
        return DeleteResult.Deleted;
    }

    public async Task<IReadOnlyList<Patient>> GetPatientsForSelectAsync()
    {
        return await _context.Patients
            .AsNoTracking()
            .OrderBy(p => p.FullName)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Doctor>> GetDoctorsForSelectAsync()
    {
        return await _context.Doctors
            .AsNoTracking()
            .OrderBy(d => d.FullName)
            .ToListAsync();
    }
}