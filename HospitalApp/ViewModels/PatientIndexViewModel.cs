using HospitalApp.Models;

namespace HospitalApp.ViewModels;

public class PatientIndexViewModel
{
    public IReadOnlyList<Patient> Patients { get; init; } = Array.Empty<Patient>();
    public string? Search { get; init; }
    public int CurrentPage { get; init; }
    public int TotalPages { get; init; }

    public bool HasPreviousPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage < TotalPages;
}