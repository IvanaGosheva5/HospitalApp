using HospitalApp.Data;
using HospitalApp.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalApp.Tests;

public static class TestDbContextFactory
{
    public static ApplicationDbContext Create()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    public static Department CreateDepartment(string name = "Cardiology")
    {
        return new Department { Name = name, Description = "Test department" };
    }

    public static Doctor CreateDoctor(int departmentId, string fullName)
    {
        return new Doctor
        {
            FullName = fullName,
            Specialty = "Cardiologist",
            Email = $"{Guid.NewGuid():N}@test.bg",
            Phone = "0888000000",
            DepartmentId = departmentId
        };
    }

    public static Patient CreatePatient(string fullName, string email)
    {
        return new Patient
        {
            FullName = fullName,
            Email = email,
            Phone = "0899000000",
            BirthDate = new DateTime(1990, 1, 1)
        };
    }
}