using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;

namespace APBD6.Repositories;

public sealed partial class AppointmentRepository
{
    private async Task<bool> ExistsAsync(string sql, int id, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);

        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        await connection.OpenAsync(cancellationToken);
        var count = Convert.ToInt32(
            await command.ExecuteScalarAsync(cancellationToken),
            CultureInfo.InvariantCulture);

        return count > 0;
    }

    private static void AddCreateParameters(SqlCommand command, CreateAppointmentCommand appointment)
    {
        command.Parameters.Add("@IdPatient", SqlDbType.Int).Value = appointment.IdPatient;
        command.Parameters.Add("@IdDoctor", SqlDbType.Int).Value = appointment.IdDoctor;
        command.Parameters.Add("@AppointmentDate", SqlDbType.DateTime2).Value = appointment.AppointmentDate;
        command.Parameters.Add("@Reason", SqlDbType.NVarChar, 250).Value = appointment.Reason;
    }

    private static void AddUpdateParameters(SqlCommand command, UpdateAppointmentCommand appointment)
    {
        command.Parameters.Add("@IdPatient", SqlDbType.Int).Value = appointment.IdPatient;
        command.Parameters.Add("@IdDoctor", SqlDbType.Int).Value = appointment.IdDoctor;
        command.Parameters.Add("@AppointmentDate", SqlDbType.DateTime2).Value = appointment.AppointmentDate;
        command.Parameters.Add("@Reason", SqlDbType.NVarChar, 250).Value = appointment.Reason;
    }

    private static void AddNullableNVarChar(SqlCommand command, string name, string? value, int size)
    {
        command.Parameters.Add(name, SqlDbType.NVarChar, size).Value =
            string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim();
    }
}
