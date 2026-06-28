using System.Data;
using System.Globalization;
using APBD6.DTOs;
using APBD6.Models;
using Microsoft.Data.SqlClient;

namespace APBD6.Repositories;

public sealed partial class AppointmentRepository : IAppointmentRepository
{
    private readonly string _connectionString;

    public AppointmentRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Missing DefaultConnection connection string.");
    }

    public async Task<IReadOnlyCollection<AppointmentListDto>> GetAppointmentsAsync(
        string? status,
        string? patientLastName,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT a.IdAppointment, a.AppointmentDate, a.Status, a.Reason,
                   p.FirstName + N' ' + p.LastName AS PatientFullName,
                   p.Email AS PatientEmail
            FROM dbo.Appointments a
            JOIN dbo.Patients p ON p.IdPatient = a.IdPatient
            WHERE (@Status IS NULL OR a.Status = @Status)
              AND (@PatientLastName IS NULL OR p.LastName = @PatientLastName)
            ORDER BY a.AppointmentDate;
            """, connection);

        AddNullableNVarChar(command, "@Status", status, 30);
        AddNullableNVarChar(command, "@PatientLastName", patientLastName, 80);

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var appointments = new List<AppointmentListDto>();
        while (await reader.ReadAsync(cancellationToken))
        {
            appointments.Add(new AppointmentListDto
            {
                IdAppointment = reader.GetInt32("IdAppointment"),
                AppointmentDate = reader.GetDateTime("AppointmentDate"),
                Status = reader.GetString("Status"),
                Reason = reader.GetString("Reason"),
                PatientFullName = reader.GetString("PatientFullName"),
                PatientEmail = reader.GetString("PatientEmail")
            });
        }

        return appointments;
    }

    public async Task<AppointmentDetailsDto?> GetAppointmentDetailsAsync(
        int idAppointment,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT a.IdAppointment, a.AppointmentDate, a.Status, a.Reason,
                   a.InternalNotes, a.CreatedAt, p.IdPatient,
                   p.FirstName + N' ' + p.LastName AS PatientFullName,
                   p.Email AS PatientEmail, p.PhoneNumber AS PatientPhoneNumber,
                   d.IdDoctor, d.FirstName + N' ' + d.LastName AS DoctorFullName,
                   d.LicenseNumber AS DoctorLicenseNumber,
                   s.Name AS DoctorSpecialization
            FROM dbo.Appointments a
            JOIN dbo.Patients p ON p.IdPatient = a.IdPatient
            JOIN dbo.Doctors d ON d.IdDoctor = a.IdDoctor
            JOIN dbo.Specializations s ON s.IdSpecialization = d.IdSpecialization
            WHERE a.IdAppointment = @IdAppointment;
            """, connection);

        command.Parameters.Add("@IdAppointment", SqlDbType.Int).Value = idAppointment;

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new AppointmentDetailsDto
        {
            IdAppointment = reader.GetInt32("IdAppointment"),
            AppointmentDate = reader.GetDateTime("AppointmentDate"),
            Status = reader.GetString("Status"),
            Reason = reader.GetString("Reason"),
            InternalNotes = reader.IsDBNull("InternalNotes") ? null : reader.GetString("InternalNotes"),
            CreatedAt = reader.GetDateTime("CreatedAt"),
            IdPatient = reader.GetInt32("IdPatient"),
            PatientFullName = reader.GetString("PatientFullName"),
            PatientEmail = reader.GetString("PatientEmail"),
            PatientPhoneNumber = reader.GetString("PatientPhoneNumber"),
            IdDoctor = reader.GetInt32("IdDoctor"),
            DoctorFullName = reader.GetString("DoctorFullName"),
            DoctorLicenseNumber = reader.GetString("DoctorLicenseNumber"),
            DoctorSpecialization = reader.GetString("DoctorSpecialization")
        };
    }

    public async Task<AppointmentRecord?> GetAppointmentRecordAsync(
        int idAppointment,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT IdAppointment, IdDoctor, AppointmentDate, Status
            FROM dbo.Appointments
            WHERE IdAppointment = @IdAppointment;
            """, connection);

        command.Parameters.Add("@IdAppointment", SqlDbType.Int).Value = idAppointment;

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        return await reader.ReadAsync(cancellationToken)
            ? new AppointmentRecord(
                reader.GetInt32("IdAppointment"),
                reader.GetInt32("IdDoctor"),
                reader.GetDateTime("AppointmentDate"),
                Enum.Parse<AppointmentStatus>(reader.GetString("Status")))
            : null;
    }

    public Task<bool> ActivePatientExistsAsync(int idPatient, CancellationToken cancellationToken)
    {
        return ExistsAsync("""
            SELECT COUNT(1)
            FROM dbo.Patients
            WHERE IdPatient = @Id AND IsActive = 1;
            """, idPatient, cancellationToken);
    }

    public Task<bool> ActiveDoctorExistsAsync(int idDoctor, CancellationToken cancellationToken)
    {
        return ExistsAsync("""
            SELECT COUNT(1)
            FROM dbo.Doctors
            WHERE IdDoctor = @Id AND IsActive = 1;
            """, idDoctor, cancellationToken);
    }

    public async Task<bool> HasDoctorScheduledConflictAsync(
        int idDoctor,
        DateTime appointmentDate,
        int? excludedAppointmentId,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            SELECT COUNT(1)
            FROM dbo.Appointments
            WHERE IdDoctor = @IdDoctor
              AND AppointmentDate = @AppointmentDate
              AND Status = N'Scheduled'
              AND (@ExcludedAppointmentId IS NULL OR IdAppointment <> @ExcludedAppointmentId);
            """, connection);

        command.Parameters.Add("@IdDoctor", SqlDbType.Int).Value = idDoctor;
        command.Parameters.Add("@AppointmentDate", SqlDbType.DateTime2).Value = appointmentDate;
        command.Parameters.Add("@ExcludedAppointmentId", SqlDbType.Int).Value =
            excludedAppointmentId is null ? DBNull.Value : excludedAppointmentId;

        await connection.OpenAsync(cancellationToken);
        var count = Convert.ToInt32(
            await command.ExecuteScalarAsync(cancellationToken),
            CultureInfo.InvariantCulture);
        return count > 0;
    }

    public async Task<int> CreateAppointmentAsync(
        CreateAppointmentCommand command,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var sqlCommand = new SqlCommand("""
            INSERT INTO dbo.Appointments (IdPatient, IdDoctor, AppointmentDate, Status, Reason)
            OUTPUT INSERTED.IdAppointment
            VALUES (@IdPatient, @IdDoctor, @AppointmentDate, N'Scheduled', @Reason);
            """, connection);

        AddCreateParameters(sqlCommand, command);

        await connection.OpenAsync(cancellationToken);
        return Convert.ToInt32(
            await sqlCommand.ExecuteScalarAsync(cancellationToken),
            CultureInfo.InvariantCulture);
    }

    public async Task<bool> UpdateAppointmentAsync(
        UpdateAppointmentCommand command,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var sqlCommand = new SqlCommand("""
            UPDATE dbo.Appointments
            SET IdPatient = @IdPatient,
                IdDoctor = @IdDoctor,
                AppointmentDate = @AppointmentDate,
                Status = @Status,
                Reason = @Reason,
                InternalNotes = @InternalNotes
            WHERE IdAppointment = @IdAppointment;
            """, connection);

        sqlCommand.Parameters.Add("@IdAppointment", SqlDbType.Int).Value = command.IdAppointment;
        AddUpdateParameters(sqlCommand, command);
        sqlCommand.Parameters.Add("@Status", SqlDbType.NVarChar, 30).Value = command.Status.ToString();
        AddNullableNVarChar(sqlCommand, "@InternalNotes", command.InternalNotes, 500);

        await connection.OpenAsync(cancellationToken);
        return await sqlCommand.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public async Task<bool> DeleteAppointmentAsync(int idAppointment, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand("""
            DELETE FROM dbo.Appointments
            WHERE IdAppointment = @IdAppointment;
            """, connection);

        command.Parameters.Add("@IdAppointment", SqlDbType.Int).Value = idAppointment;

        await connection.OpenAsync(cancellationToken);
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

}
