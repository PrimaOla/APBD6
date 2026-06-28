using APBD6.DTOs;
using APBD6.Models;
using APBD6.Repositories;

namespace APBD6.Services;

public sealed class AppointmentService : IAppointmentService
{
    private readonly IAppointmentRepository _repository;

    public AppointmentService(IAppointmentRepository repository)
    {
        _repository = repository;
    }

    public async Task<ServiceResult<IReadOnlyCollection<AppointmentListDto>>> GetAppointmentsAsync(
        string? status,
        string? patientLastName,
        CancellationToken cancellationToken)
    {
        if (!TryNormalizeStatus(status, out var normalizedStatus))
        {
            return ServiceResult<IReadOnlyCollection<AppointmentListDto>>.BadRequest(
                "Status must be one of: Scheduled, Completed, Cancelled.");
        }

        var appointments = await _repository.GetAppointmentsAsync(
            normalizedStatus,
            NormalizeOptional(patientLastName),
            cancellationToken);

        return ServiceResult<IReadOnlyCollection<AppointmentListDto>>.Ok(appointments);
    }

    public async Task<ServiceResult<AppointmentDetailsDto>> GetAppointmentAsync(
        int idAppointment,
        CancellationToken cancellationToken)
    {
        var appointment = await _repository.GetAppointmentDetailsAsync(idAppointment, cancellationToken);

        return appointment is null
            ? ServiceResult<AppointmentDetailsDto>.NotFound("Appointment was not found.")
            : ServiceResult<AppointmentDetailsDto>.Ok(appointment);
    }

    public async Task<ServiceResult<AppointmentDetailsDto>> CreateAppointmentAsync(
        CreateAppointmentRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request.AppointmentDate <= DateTime.UtcNow)
        {
            return ServiceResult<AppointmentDetailsDto>.BadRequest("Appointment date must be in the future.");
        }

        var validation = await ValidateBaseRequestAsync(
            request.IdPatient,
            request.IdDoctor,
            request.Reason,
            cancellationToken);

        if (validation is not null)
        {
            return validation;
        }

        if (await HasConflictAsync(request.IdDoctor, request.AppointmentDate, null, cancellationToken))
        {
            return ServiceResult<AppointmentDetailsDto>.Conflict(
                "Doctor already has a scheduled appointment at this time.");
        }

        var idAppointment = await _repository.CreateAppointmentAsync(
            new CreateAppointmentCommand(
                request.IdPatient,
                request.IdDoctor,
                request.AppointmentDate,
                request.Reason.Trim()),
            cancellationToken);

        var appointment = await _repository.GetAppointmentDetailsAsync(idAppointment, cancellationToken)
            ?? throw new InvalidOperationException("Created appointment could not be loaded.");

        return ServiceResult<AppointmentDetailsDto>.Created(appointment);
    }

    public async Task<ServiceResult<AppointmentDetailsDto>> UpdateAppointmentAsync(
        int idAppointment,
        UpdateAppointmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var current = await _repository.GetAppointmentRecordAsync(idAppointment, cancellationToken);
        if (current is null)
        {
            return ServiceResult<AppointmentDetailsDto>.NotFound("Appointment was not found.");
        }

        if (current.Status == AppointmentStatus.Completed && current.AppointmentDate != request.AppointmentDate)
        {
            return ServiceResult<AppointmentDetailsDto>.Conflict(
                "Completed appointment date cannot be changed.");
        }

        if (request.Status == AppointmentStatus.Scheduled && request.AppointmentDate <= DateTime.UtcNow)
        {
            return ServiceResult<AppointmentDetailsDto>.BadRequest("Scheduled appointment date must be in the future.");
        }

        var validation = await ValidateBaseRequestAsync(
            request.IdPatient,
            request.IdDoctor,
            request.Reason,
            cancellationToken);

        if (validation is not null)
        {
            return validation;
        }

        if (request.Status == AppointmentStatus.Scheduled
            && await HasConflictAsync(request.IdDoctor, request.AppointmentDate, idAppointment, cancellationToken))
        {
            return ServiceResult<AppointmentDetailsDto>.Conflict(
                "Doctor already has a scheduled appointment at this time.");
        }

        await _repository.UpdateAppointmentAsync(
            new UpdateAppointmentCommand(
                idAppointment,
                request.IdPatient,
                request.IdDoctor,
                request.AppointmentDate,
                request.Status,
                request.Reason.Trim(),
                NormalizeOptional(request.InternalNotes)),
            cancellationToken);

        var appointment = await _repository.GetAppointmentDetailsAsync(idAppointment, cancellationToken)
            ?? throw new InvalidOperationException("Updated appointment could not be loaded.");

        return ServiceResult<AppointmentDetailsDto>.Ok(appointment);
    }

    public async Task<ServiceResult<object>> DeleteAppointmentAsync(
        int idAppointment,
        CancellationToken cancellationToken)
    {
        var current = await _repository.GetAppointmentRecordAsync(idAppointment, cancellationToken);
        if (current is null)
        {
            return ServiceResult<object>.NotFound("Appointment was not found.");
        }

        if (current.Status == AppointmentStatus.Completed)
        {
            return ServiceResult<object>.Conflict("Completed appointment cannot be deleted.");
        }

        await _repository.DeleteAppointmentAsync(idAppointment, cancellationToken);
        return ServiceResult<object>.Ok(new object());
    }

    private async Task<ServiceResult<AppointmentDetailsDto>?> ValidateBaseRequestAsync(
        int idPatient,
        int idDoctor,
        string reason,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 250)
        {
            return ServiceResult<AppointmentDetailsDto>.BadRequest(
                "Reason is required and must not exceed 250 characters.");
        }

        if (!await _repository.ActivePatientExistsAsync(idPatient, cancellationToken))
        {
            return ServiceResult<AppointmentDetailsDto>.BadRequest("Patient does not exist or is inactive.");
        }

        if (!await _repository.ActiveDoctorExistsAsync(idDoctor, cancellationToken))
        {
            return ServiceResult<AppointmentDetailsDto>.BadRequest("Doctor does not exist or is inactive.");
        }

        return null;
    }

    private Task<bool> HasConflictAsync(
        int idDoctor,
        DateTime appointmentDate,
        int? excludedAppointmentId,
        CancellationToken cancellationToken)
    {
        return _repository.HasDoctorScheduledConflictAsync(
            idDoctor,
            appointmentDate,
            excludedAppointmentId,
            cancellationToken);
    }

    private static bool TryNormalizeStatus(string? status, out string? normalizedStatus)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            normalizedStatus = null;
            return true;
        }

        if (!Enum.TryParse<AppointmentStatus>(status, ignoreCase: true, out var parsed))
        {
            normalizedStatus = null;
            return false;
        }

        normalizedStatus = parsed.ToString();
        return true;
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
