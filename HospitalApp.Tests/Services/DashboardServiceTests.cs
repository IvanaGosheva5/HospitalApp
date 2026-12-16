using HospitalApp.Data;
using HospitalApp.Models;
using HospitalApp.Services;
using Xunit;

namespace HospitalApp.Tests.Services;

public class DashboardServiceTests
{
    [Fact]
    public async Task GetStatisticsAsync_ReturnsZeros_ForEmptyDatabase()
    {
        await using var context = TestDbContextFactory.Create();
        var service = new DashboardService(context);

        var result = await service.GetStatisticsAsync();

        Assert.Equal(0, result.DepartmentsCount);
        Assert.Equal(0, result.DoctorsCount);
        Assert.Equal(0, result.PatientsCount);
        Assert.Equal(0, result.MedicalRecordsCount);
        Assert.Equal(0, result.UpcomingAppointmentsCount);
        Assert.Equal(0, result.UsersCount);
    }

    [Fact]
    public async Task GetStatisticsAsync_CountsEntities_AndOnlyUpcomingAppointments()
    {
        await using var context = TestDbContextFactory.Create();

        var cardiology = TestDbContextFactory.CreateDepartment("Cardiology");
        var neurology = TestDbContextFactory.CreateDepartment("Neurology");
        context.Departments.AddRange(cardiology, neurology);
        await context.SaveChangesAsync();

        var doctor = TestDbContextFactory.CreateDoctor(cardiology.Id, "Dr. Adams");
        var patient = TestDbContextFactory.CreatePatient("Anna Ivanova", "anna@test.bg");
        context.Doctors.Add(doctor);
        context.Patients.Add(patient);
        await context.SaveChangesAsync();

        context.MedicalRecords.Add(new MedicalRecord
        {
            PatientId = patient.Id,
            DoctorId = doctor.Id,
            Diagnosis = "Flu",
            VisitDate = DateTime.Today.AddDays(-1)
        });

        context.Appointments.AddRange(
            new Appointment { PatientName = "Past", PatientPhone = "0888111111", Date = DateTime.Today.AddDays(-1), Reason = "Past visit", DoctorId = doctor.Id },
            new Appointment { PatientName = "Future", PatientPhone = "0888222222", Date = DateTime.Today.AddDays(1), Reason = "Future visit", DoctorId = doctor.Id });

        context.Users.AddRange(
            new ApplicationUser { UserName = "admin@test.bg", Email = "admin@test.bg", FullName = "Admin" },
            new ApplicationUser { UserName = "user@test.bg", Email = "user@test.bg", FullName = "User" });

        await context.SaveChangesAsync();
        var service = new DashboardService(context);

        var result = await service.GetStatisticsAsync();

        Assert.Equal(2, result.DepartmentsCount);
        Assert.Equal(1, result.DoctorsCount);
        Assert.Equal(1, result.PatientsCount);
        Assert.Equal(1, result.MedicalRecordsCount);
        Assert.Equal(1, result.UpcomingAppointmentsCount);
        Assert.Equal(2, result.UsersCount);
    }
}