using APBD6.Models;

namespace APBD6.Repositories;

public sealed record CreateAppointmentCommand(
    int IdPatient,
    int IdDoctor,
    DateTime AppointmentDate,
    string Reason);

public sealed record UpdateAppointmentCommand(
    int IdAppointment,
    int IdPatient,
    int IdDoctor,
    DateTime AppointmentDate,
    AppointmentStatus Status,
    string Reason,
    string? InternalNotes);
