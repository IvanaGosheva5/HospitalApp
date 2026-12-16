using HospitalApp.Common;
using HospitalApp.Data;
using HospitalApp.Models;
using HospitalApp.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HospitalApp.Tests.Services;

public class PatientServiceTests
{
    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var context = TestDbContextFactory.Create();

        var department = TestDbContextFactory.CreateDepartment();
        context.Departments.Add(department);
        await context.SaveChangesAsync();

        var doctor = TestDbContextFactory.CreateDoctor(department.Id, "Dr. House");
        context.Doctors.Add(doctor);
        context.Patients.AddRange(
            TestDbContextFactory.CreatePatient("Boris Petrov", "boris@test.bg"),
            TestDbContextFactory.CreatePatient("Anna Ivanova", "anna@test.bg"),
            TestDbContextFactory.CreatePatient("Victor Georgiev", "victor@test.bg"));
        await context.SaveChangesAsync();

        var boris = await context.Patients.SingleAsync(p => p.Email == "boris@test.bg");
        context.MedicalRecords.Add(new MedicalRecord
        {
            PatientId = boris.Id,
            DoctorId = doctor.Id,
            Diagnosis = "Flu",
            VisitDate = DateTime.Today.AddDays(-1)
        });
        await context.SaveChangesAsync();

        // Започваме всеки тест с "чист" context, както при истинска HTTP заявка
        context.ChangeTracker.Clear();
        return context;
    }

    private static Task<Patient> FindAsync(ApplicationDbContext context, string email)
    {
        return context.Patients.AsNoTracking().SingleAsync(p => p.Email == email);
    }

    // ---------- GetPagedAsync ----------

    [Fact]
    public async Task GetPagedAsync_ReturnsFirstPageOrderedByName()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);

        var result = await service.GetPagedAsync(null, 1, 2);

        Assert.Equal(2, result.Patients.Count);
        Assert.Equal("Anna Ivanova", result.Patients[0].FullName);
        Assert.Equal("Boris Petrov", result.Patients[1].FullName);
        Assert.Equal(1, result.CurrentPage);
        Assert.Equal(2, result.TotalPages);
    }

    [Fact]
    public async Task GetPagedAsync_ReturnsSecondPage()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);

        var result = await service.GetPagedAsync(null, 2, 2);

        Assert.Single(result.Patients);
        Assert.Equal("Victor Georgiev", result.Patients[0].FullName);
        Assert.True(result.HasPreviousPage);
        Assert.False(result.HasNextPage);
    }

    [Fact]
    public async Task GetPagedAsync_ReturnsLastPage_WhenPageIsTooHigh()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);

        var result = await service.GetPagedAsync(null, 99, 2);

        Assert.Equal(2, result.CurrentPage);
    }

    [Fact]
    public async Task GetPagedAsync_FiltersByName()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);

        var result = await service.GetPagedAsync("Anna", 1, 5);

        Assert.Single(result.Patients);
        Assert.Equal("anna@test.bg", result.Patients[0].Email);
    }

    [Fact]
    public async Task GetPagedAsync_FiltersByEmail()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);

        var result = await service.GetPagedAsync("victor@", 1, 5);

        Assert.Single(result.Patients);
        Assert.Equal("Victor Georgiev", result.Patients[0].FullName);
    }

    [Fact]
    public async Task GetPagedAsync_TrimsSearchText()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);

        var result = await service.GetPagedAsync("   Anna   ", 1, 5);

        Assert.Equal("Anna", result.Search);
        Assert.Single(result.Patients);
    }

    [Fact]
    public async Task GetPagedAsync_ReturnsEmptyList_WhenNothingMatches()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);

        var result = await service.GetPagedAsync("NoSuchPatient", 1, 5);

        Assert.Empty(result.Patients);
        Assert.Equal(1, result.TotalPages);
    }

    // ---------- GetByIdAsync / GetWithRecordsAsync ----------

    [Fact]
    public async Task GetByIdAsync_ReturnsPatient_WhenExists()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);
        var anna = await FindAsync(context, "anna@test.bg");

        var result = await service.GetByIdAsync(anna.Id);

        Assert.NotNull(result);
        Assert.Equal("Anna Ivanova", result.FullName);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenMissing()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);

        var result = await service.GetByIdAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetWithRecordsAsync_IncludesRecordsAndDoctor()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);
        var boris = await FindAsync(context, "boris@test.bg");

        var result = await service.GetWithRecordsAsync(boris.Id);

        Assert.NotNull(result);
        var record = Assert.Single(result.MedicalRecords);
        Assert.Equal("Flu", record.Diagnosis);
        Assert.Equal("Dr. House", record.Doctor?.FullName);
    }

    // ---------- ValidateAsync ----------

    [Fact]
    public async Task ValidateAsync_ReturnsNoErrors_ForValidPatient()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);
        var patient = TestDbContextFactory.CreatePatient("New Patient", "new@test.bg");

        var errors = await service.ValidateAsync(patient);

        Assert.Empty(errors);
    }

    [Fact]
    public async Task ValidateAsync_ReturnsError_ForFutureBirthDate()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);
        var patient = TestDbContextFactory.CreatePatient("New Patient", "new@test.bg");
        patient.BirthDate = DateTime.Today.AddDays(1);

        var errors = await service.ValidateAsync(patient);

        var error = Assert.Single(errors);
        Assert.Equal(nameof(Patient.BirthDate), error.Field);
    }

    [Fact]
    public async Task ValidateAsync_ReturnsError_ForDuplicateEmail()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);
        var patient = TestDbContextFactory.CreatePatient("Another Anna", "anna@test.bg");

        var errors = await service.ValidateAsync(patient);

        var error = Assert.Single(errors);
        Assert.Equal(nameof(Patient.Email), error.Field);
    }

    [Fact]
    public async Task ValidateAsync_AllowsOwnEmail_WhenEditingSamePatient()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);
        var anna = await FindAsync(context, "anna@test.bg");

        var errors = await service.ValidateAsync(anna);

        Assert.Empty(errors);
    }

    // ---------- CreateAsync / UpdateAsync ----------

    [Fact]
    public async Task CreateAsync_AddsPatientToDatabase()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);

        await service.CreateAsync(TestDbContextFactory.CreatePatient("New Patient", "new@test.bg"));

        Assert.Equal(4, await context.Patients.CountAsync());
        Assert.True(await context.Patients.AnyAsync(p => p.Email == "new@test.bg"));
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingPatient()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);
        var anna = await FindAsync(context, "anna@test.bg");
        anna.Phone = "0877123456";

        var result = await service.UpdateAsync(anna);

        Assert.True(result);
        context.ChangeTracker.Clear();
        var updated = await context.Patients.SingleAsync(p => p.Id == anna.Id);
        Assert.Equal("0877123456", updated.Phone);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalse_WhenPatientIsMissing()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);
        var missing = TestDbContextFactory.CreatePatient("Ghost", "ghost@test.bg");
        missing.Id = 999;

        var result = await service.UpdateAsync(missing);

        Assert.False(result);
    }

    // ---------- DeleteAsync ----------

    [Fact]
    public async Task DeleteAsync_DeletesPatientWithoutRecords()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);
        var anna = await FindAsync(context, "anna@test.bg");

        var result = await service.DeleteAsync(anna.Id);

        Assert.Equal(DeleteResult.Deleted, result);
        Assert.False(await context.Patients.AnyAsync(p => p.Id == anna.Id));
    }

    [Fact]
    public async Task DeleteAsync_ReturnsHasDependencies_WhenPatientHasRecords()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);
        var boris = await FindAsync(context, "boris@test.bg");

        var result = await service.DeleteAsync(boris.Id);

        Assert.Equal(DeleteResult.HasDependencies, result);
        Assert.True(await context.Patients.AnyAsync(p => p.Id == boris.Id));
    }

    [Fact]
    public async Task DeleteAsync_ReturnsNotFound_WhenPatientIsMissing()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new PatientService(context);

        var result = await service.DeleteAsync(999);

        Assert.Equal(DeleteResult.NotFound, result);
    }
}