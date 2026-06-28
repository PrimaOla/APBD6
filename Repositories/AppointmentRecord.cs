using APBD6.Models;

namespace APBD6.Repositories;

public sealed record AppointmentRecord(
    int IdAppointment,
    int IdDoctor,
    DateTime AppointmentDate,
    AppointmentStatus Status);
