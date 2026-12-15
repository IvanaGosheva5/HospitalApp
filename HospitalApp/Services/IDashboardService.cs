using HospitalApp.ViewModels;

namespace HospitalApp.Services;

public interface IDashboardService
{
    Task<AdminDashboardViewModel> GetStatisticsAsync();
}