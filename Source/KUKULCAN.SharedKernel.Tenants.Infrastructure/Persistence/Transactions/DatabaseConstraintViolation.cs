using System.Reflection;

namespace KUKULCAN.SharedKernel.Tenants.Infrastructure.Persistence.Transactions;

internal static class DatabaseConstraintViolation
{
    public static bool IsUniqueViolation(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            Type type = current.GetType();
            string? typeName = type.FullName;
            if (typeName is "Microsoft.Data.SqlClient.SqlException" && ReadNumber(current) is 2601 or 2627)
                return true;
            if (typeName is "Npgsql.PostgresException" && ReadString(current, "SqlState") == "23505")
                return true;
            if (typeName is "MySql.Data.MySqlClient.MySqlException" && ReadNumber(current) == 1062)
                return true;
        }

        return false;
    }

    private static int? ReadNumber(Exception exception)
        => exception.GetType().GetProperty("Number", BindingFlags.Public | BindingFlags.Instance)?.GetValue(exception) as int?;

    private static string? ReadString(Exception exception, string propertyName)
        => exception.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance)?.GetValue(exception) as string;
}
