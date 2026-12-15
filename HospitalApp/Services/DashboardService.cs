using HospitalApp.Data;
using HospitalApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HospitalApp.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _context;

    public DashboardService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AdminDashboardViewModel> GetStatisticsAsync()
    {
        var today = DateTime.Today;

        return new AdminDashboardViewModel
        {
            DepartmentsCount = await _context.Departments.CountAsync(),
            DoctorsCount = await _context.Doctors.CountAsync(),
            PatientsCount = await _context.Patients.CountAsync(),
            MedicalRecordsCount = await _context.MedicalRecords.CountAsync(),
            UpcomingAppointmentsCount = await _context.Appointments.CountAsync(a => a.Date >= today),
            UsersCount = await _context.Users.CountAsync()
        };
    }
}