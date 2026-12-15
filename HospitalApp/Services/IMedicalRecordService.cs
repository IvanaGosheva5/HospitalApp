using HospitalApp.Common;
using HospitalApp.Models;
using HospitalApp.ViewModels;

namespace HospitalApp.Services;

public interface IMedicalRecordService
{
    Task<MedicalRecordIndexViewModel> GetPagedAsync(string? search, int page, int pageSize);
    Task<MedicalRecord?> GetDetailsAsync(int id);
    Task<MedicalRecord?> GetByIdAsync(int id);
    Task<IReadOnlyList<ValidationError>> ValidateAsync(MedicalRecord record);
    Task CreateAsync(MedicalRecord record);
    Task<bool> UpdateAsync(MedicalRecord record);
    Task<DeleteResult> DeleteAsync(int id);
    Task<IReadOnlyList<Patient>> GetPatientsForSelectAsync();
    Task<IReadOnlyList<Doctor>> GetDoctorsForSelectAsync();
}