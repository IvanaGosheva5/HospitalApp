using HospitalApp.Common;
using HospitalApp.Models;
using HospitalApp.ViewModels;

namespace HospitalApp.Services;

public interface IPatientService
{
    Task<PatientIndexViewModel> GetPagedAsync(string? search, int page, int pageSize);
    Task<Patient?> GetByIdAsync(int id);
    Task<Patient?> GetWithRecordsAsync(int id);
    Task<IReadOnlyList<ValidationError>> ValidateAsync(Patient patient);
    Task CreateAsync(Patient patient);
    Task<bool> UpdateAsync(Patient patient);
    Task<DeleteResult> DeleteAsync(int id);
}