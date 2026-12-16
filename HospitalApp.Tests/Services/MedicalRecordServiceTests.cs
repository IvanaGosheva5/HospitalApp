using HospitalApp.Common;
using HospitalApp.Data;
using HospitalApp.Models;
using HospitalApp.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HospitalApp.Tests.Services;

public class MedicalRecordServiceTests
{
    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var context = TestDbContextFactory.Create();

        var department = TestDbContextFactory.CreateDepartment();
        context.Departments.Add(department);
        await context.SaveChangesAsync();

        var adams = TestDbContextFactory.CreateDoctor(department.Id, "Dr. Adams");
        var brown = TestDbContextFactory.CreateDoctor(department.Id, "Dr. Brown");
        var anna = TestDbContextFactory.CreatePatient("Anna Ivanova", "anna@test.bg");
        var boris = TestDbContextFactory.CreatePatient("Boris Petrov", "boris@test.bg");
        context.Doctors.AddRange(brown, adams);
        context.Patients.AddRange(boris, anna);
        await context.SaveChangesAsync();

        context.MedicalRecords.AddRange(
            new MedicalRecord { PatientId = anna.Id, DoctorId = adams.Id, Diagnosis = "Flu", VisitDate = DateTime.Today.AddDays(-10) },
            new MedicalRecord { PatientId = boris.Id, DoctorId = brown.Id, Diagnosis = "Migraine", VisitDate = DateTime.Today.AddDays(-2) },
            new MedicalRecord { PatientId = anna.Id, DoctorId = brown.Id, Diagnosis = "Check-up", VisitDate = DateTime.Today.AddDays(-5) });
        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();
        return context;
    }

    private static Task<MedicalRecord> FindAsync(ApplicationDbContext context, string diagnosis)
    {
        return context.MedicalRecords.AsNoTracking().SingleAsync(r => r.Diagnosis == diagnosis);
    }

    // ---------- GetPagedAsync ----------

    [Fact]
    public async Task GetPagedAsync_ReturnsNewestRecordsFirst()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);

        var result = await service.GetPagedAsync(null, 1, 10);

        Assert.Equal(new[] { "Migraine", "Check-up", "Flu" }, result.Records.Select(r => r.Diagnosis));
    }

    [Fact]
    public async Task GetPagedAsync_ReturnsSecondPage()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);

        var result = await service.GetPagedAsync(null, 2, 2);

        var record = Assert.Single(result.Records);
        Assert.Equal("Flu", record.Diagnosis);
        Assert.Equal(2, result.TotalPages);
    }

    [Theory]
    [InlineData("Flu", 1)]
    [InlineData("Anna", 2)]
    [InlineData("Brown", 2)]
    [InlineData("Nothing", 0)]
    public async Task GetPagedAsync_FiltersByDiagnosisPatientOrDoctor(string search, int expectedCount)
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);

        var result = await service.GetPagedAsync(search, 1, 10);

        Assert.Equal(expectedCount, result.Records.Count);
    }

    // ---------- GetDetailsAsync / GetByIdAsync ----------

    [Fact]
    public async Task GetDetailsAsync_IncludesPatientAndDoctor()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);
        var flu = await FindAsync(context, "Flu");

        var result = await service.GetDetailsAsync(flu.Id);

        Assert.NotNull(result);
        Assert.Equal("Anna Ivanova", result.Patient?.FullName);
        Assert.Equal("Dr. Adams", result.Doctor?.FullName);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsRecord_WhenExists()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);
        var flu = await FindAsync(context, "Flu");

        var result = await service.GetByIdAsync(flu.Id);

        Assert.NotNull(result);
        Assert.Equal("Flu", result.Diagnosis);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenMissing()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);

        Assert.Null(await service.GetByIdAsync(999));
    }

    // ---------- ValidateAsync ----------

    [Fact]
    public async Task ValidateAsync_ReturnsNoErrors_ForValidRecord()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);
        var flu = await FindAsync(context, "Flu");

        var errors = await service.ValidateAsync(flu);

        Assert.Empty(errors);
    }

    [Fact]
    public async Task ValidateAsync_ReturnsErrors_ForFutureDateAndMissingPatientAndDoctor()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);
        var record = new MedicalRecord
        {
            PatientId = 999,
            DoctorId = 999,
            Diagnosis = "Test",
            VisitDate = DateTime.Today.AddDays(1)
        };

        var errors = await service.ValidateAsync(record);

        Assert.Equal(3, errors.Count);
        Assert.Contains(errors, e => e.Field == nameof(MedicalRecord.VisitDate));
        Assert.Contains(errors, e => e.Field == nameof(MedicalRecord.PatientId));
        Assert.Contains(errors, e => e.Field == nameof(MedicalRecord.DoctorId));
    }

    // ---------- CreateAsync / UpdateAsync ----------

    [Fact]
    public async Task CreateAsync_AddsRecordToDatabase()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);
        var flu = await FindAsync(context, "Flu");

        await service.CreateAsync(new MedicalRecord
        {
            PatientId = flu.PatientId,
            DoctorId = flu.DoctorId,
            Diagnosis = "Allergy",
            VisitDate = DateTime.Today
        });

        Assert.Equal(4, await context.MedicalRecords.CountAsync());
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingRecord()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);
        var flu = await FindAsync(context, "Flu");
        flu.Diagnosis = "Seasonal flu";

        var result = await service.UpdateAsync(flu);

        Assert.True(result);
        context.ChangeTracker.Clear();
        Assert.True(await context.MedicalRecords.AnyAsync(r => r.Diagnosis == "Seasonal flu"));
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFalse_WhenRecordIsMissing()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);
        var missing = new MedicalRecord { Id = 999, PatientId = 1, DoctorId = 1, Diagnosis = "X", VisitDate = DateTime.Today };

        Assert.False(await service.UpdateAsync(missing));
    }

    // ---------- DeleteAsync ----------

    [Fact]
    public async Task DeleteAsync_DeletesExistingRecord()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);
        var flu = await FindAsync(context, "Flu");

        var result = await service.DeleteAsync(flu.Id);

        Assert.Equal(DeleteResult.Deleted, result);
        Assert.Equal(2, await context.MedicalRecords.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_ReturnsNotFound_WhenRecordIsMissing()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);

        Assert.Equal(DeleteResult.NotFound, await service.DeleteAsync(999));
    }

    // ---------- Selection lists ----------

    [Fact]
    public async Task GetPatientsForSelectAsync_ReturnsPatientsOrderedByName()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);

        var result = await service.GetPatientsForSelectAsync();

        Assert.Equal(new[] { "Anna Ivanova", "Boris Petrov" }, result.Select(p => p.FullName));
    }

    [Fact]
    public async Task GetDoctorsForSelectAsync_ReturnsDoctorsOrderedByName()
    {
        await using var context = await CreateSeededContextAsync();
        var service = new MedicalRecordService(context);

        var result = await service.GetDoctorsForSelectAsync();

        Assert.Equal(new[] { "Dr. Adams", "Dr. Brown" }, result.Select(d => d.FullName));
    }
}