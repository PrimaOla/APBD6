using Microsoft.Data.SqlClient;

namespace APBD6.Repositories;

internal static class SqlDataReaderExtensions
{
    public static int GetInt32(this SqlDataReader reader, string name)
    {
        return reader.GetInt32(reader.GetOrdinal(name));
    }

    public static DateTime GetDateTime(this SqlDataReader reader, string name)
    {
        return reader.GetDateTime(reader.GetOrdinal(name));
    }

    public static string GetString(this SqlDataReader reader, string name)
    {
        return reader.GetString(reader.GetOrdinal(name));
    }

    public static bool IsDBNull(this SqlDataReader reader, string name)
    {
        return reader.IsDBNull(reader.GetOrdinal(name));
    }
}
