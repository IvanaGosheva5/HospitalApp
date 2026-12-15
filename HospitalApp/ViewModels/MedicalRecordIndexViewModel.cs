using HospitalApp.Models;

namespace HospitalApp.ViewModels;

public class MedicalRecordIndexViewModel
{
    public IReadOnlyList<MedicalRecord> Records { get; init; } = Array.Empty<MedicalRecord>();
    public string? Search { get; init; }
    public int CurrentPage { get; init; }
    public int TotalPages { get; init; }

    public bool HasPreviousPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage < TotalPages;
}