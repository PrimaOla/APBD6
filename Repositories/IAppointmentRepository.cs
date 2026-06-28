using APBD6.DTOs;

namespace APBD6.Repositories;

public interface IAppointmentRepository
{
    Task<IReadOnlyCollection<AppointmentListDto>> GetAppointmentsAsync(
        string? status,
        string? patientLastName,
        CancellationToken cancellationToken);

    Task<AppointmentDetailsDto?> GetAppointmentDetailsAsync(
        int idAppointment,
        CancellationToken cancellationToken);

    Task<AppointmentRecord?> GetAppointmentRecordAsync(int idAppointment, CancellationToken cancellationToken);

    Task<bool> ActivePatientExistsAsync(int idPatient, CancellationToken cancellationToken);

    Task<bool> ActiveDoctorExistsAsync(int idDoctor, CancellationToken cancellationToken);

    Task<bool> HasDoctorScheduledConflictAsync(
        int idDoctor,
        DateTime appointmentDate,
        int? excludedAppointmentId,
        CancellationToken cancellationToken);

    Task<int> CreateAppointmentAsync(CreateAppointmentCommand command, CancellationToken cancellationToken);

    Task<bool> UpdateAppointmentAsync(UpdateAppointmentCommand command, CancellationToken cancellationToken);

    Task<bool> DeleteAppointmentAsync(int idAppointment, CancellationToken cancellationToken);
}
