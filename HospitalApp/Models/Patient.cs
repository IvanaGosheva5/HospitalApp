using System.ComponentModel.DataAnnotations;

namespace HospitalApp.Models;

public class Patient
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Името на пациента е задължително")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Името трябва да е между 2 и 100 символа")]
    [Display(Name = "Три имена")]
    public string FullName { get; set; } = null!;

    [Required(ErrorMessage = "Имейлът е задължителен")]
    [EmailAddress(ErrorMessage = "Въведете валиден имейл адрес")]
    [StringLength(150, ErrorMessage = "Имейлът не може да е повече от 150 символа")]
    [Display(Name = "Имейл")]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Телефонът е задължителен")]
    [Phone(ErrorMessage = "Въведете валиден телефонен номер")]
    [Display(Name = "Телефон")]
    public string Phone { get; set; } = null!;

    [Required(ErrorMessage = "Датата на раждане е задължителна")]
    [DataType(DataType.Date)]
    [Display(Name = "Дата на раждане")]
    public DateTime BirthDate { get; set; }

    [StringLength(250, ErrorMessage = "Адресът не може да е повече от 250 символа")]
    [Display(Name = "Адрес")]
    public string? Address { get; set; }

    public ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();
}