using System.Data.Common;
using Backend.Application.Common.Abstractions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Backend.Infrastructure.Persistence;

/// <summary>Tells Postgres the active tenant of every connection, so Row-Level Security filters its rows.</summary>
internal sealed class TenantSessionInterceptor : DbConnectionInterceptor
{
    public const string TenantSetting = "app.tenant_id";

    private const string SetTenantSql = $"SELECT set_config('{TenantSetting}', @tenant_id, false)";

    private readonly ICurrentUser _currentUser;

    public TenantSessionInterceptor(ICurrentUser currentUser)
    {
        _currentUser = currentUser;
    }

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = CreateSetTenantCommand(connection);
        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        await using var command = CreateSetTenantCommand(connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private DbCommand CreateSetTenantCommand(DbConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = SetTenantSql;
        var tenant = command.CreateParameter();
        tenant.ParameterName = "tenant_id";
        tenant.Value = _currentUser.TenantId?.ToString() ?? string.Empty;
        command.Parameters.Add(tenant);
        return command;
    }
}
