using APBD6.DTOs;

namespace APBD6.Services;

public interface IAppointmentService
{
    Task<ServiceResult<IReadOnlyCollection<AppointmentListDto>>> GetAppointmentsAsync(
        string? status,
        string? patientLastName,
        CancellationToken cancellationToken);

    Task<ServiceResult<AppointmentDetailsDto>> GetAppointmentAsync(
        int idAppointment,
        CancellationToken cancellationToken);

    Task<ServiceResult<AppointmentDetailsDto>> CreateAppointmentAsync(
        CreateAppointmentRequestDto request,
        CancellationToken cancellationToken);

    Task<ServiceResult<AppointmentDetailsDto>> UpdateAppointmentAsync(
        int idAppointment,
        UpdateAppointmentRequestDto request,
        CancellationToken cancellationToken);

    Task<ServiceResult<object>> DeleteAppointmentAsync(int idAppointment, CancellationToken cancellationToken);
}
