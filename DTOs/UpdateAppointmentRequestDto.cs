using System.ComponentModel.DataAnnotations;
using APBD6.Models;

namespace APBD6.DTOs;

public sealed class UpdateAppointmentRequestDto
{
    public int IdPatient { get; set; }
    public int IdDoctor { get; set; }
    public DateTime AppointmentDate { get; set; }
    public AppointmentStatus Status { get; set; }

    [Required]
    [MaxLength(250)]
    public string Reason { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? InternalNotes { get; set; }
}
