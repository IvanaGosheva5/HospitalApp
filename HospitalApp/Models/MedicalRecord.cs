using System.ComponentModel.DataAnnotations;

namespace HospitalApp.Models;

public class MedicalRecord
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Изберете пациент")]
    [Display(Name = "Пациент")]
    public int PatientId { get; set; }

    [Required(ErrorMessage = "Изберете лекар")]
    [Display(Name = "Лекар")]
    public int DoctorId { get; set; }

    [Required(ErrorMessage = "Диагнозата е задължителна")]
    [StringLength(300, MinimumLength = 2, ErrorMessage = "Диагнозата трябва да е между 2 и 300 символа")]
    [Display(Name = "Диагноза")]
    public string Diagnosis { get; set; } = null!;

    [StringLength(2000, ErrorMessage = "Бележките не могат да са повече от 2000 символа")]
    [Display(Name = "Бележки")]
    public string? Notes { get; set; }

    [Required(ErrorMessage = "Датата на прегледа е задължителна")]
    [DataType(DataType.Date)]
    [Display(Name = "Дата на прегледа")]
    public DateTime VisitDate { get; set; }

    public Patient? Patient { get; set; }
    public Doctor? Doctor { get; set; }
}