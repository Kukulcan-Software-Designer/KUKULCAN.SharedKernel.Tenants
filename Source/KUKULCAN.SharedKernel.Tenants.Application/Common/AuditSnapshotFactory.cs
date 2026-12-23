using System.Text.Json;
using KUKULCAN.SharedKernel.Tenants.Application.Abstractions;

namespace KUKULCAN.SharedKernel.Tenants.Application.Common;

internal static class AuditSnapshotFactory
{
/// <summary>Defines the Application contract member.</summary>
    public static string Serialize(object values) =>
        JsonSerializer.Serialize(values);
}
