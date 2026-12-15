using HospitalApp.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace HospitalApp.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Department> Departments { get; set; }
    public DbSet<Doctor> Doctors { get; set; }
    public DbSet<Appointment> Appointments { get; set; }
    public DbSet<Patient> Patients { get; set; }
    public DbSet<MedicalRecord> MedicalRecords { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Уникален имейл на ниво база данни (database validation)
        modelBuilder.Entity<Patient>()
            .HasIndex(patient => patient.Email)
            .IsUnique();

        // Пациент с картони не може да бъде изтрит случайно
        modelBuilder.Entity<MedicalRecord>()
            .HasOne(record => record.Patient)
            .WithMany(patient => patient.MedicalRecords)
            .HasForeignKey(record => record.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MedicalRecord>()
            .HasOne(record => record.Doctor)
            .WithMany()
            .HasForeignKey(record => record.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}