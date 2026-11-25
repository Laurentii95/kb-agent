using System.Data.Common;
using Backend.Application.Common.Abstractions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Backend.Infrastructure.Persistence;

/// <summary>Tells Postgres the active tenant and the current user of every connection, so Row-Level Security filters its rows.</summary>
internal sealed class TenantSessionInterceptor : DbConnectionInterceptor
{
    public const string TenantSetting = "app.tenant_id";

    public const string UserSetting = "app.user_id";

    private const string SetSessionSql =
        $"SELECT set_config('{TenantSetting}', @tenant_id, false), set_config('{UserSetting}', @user_id, false)";

    private readonly ICurrentUser _currentUser;

    public TenantSessionInterceptor(ICurrentUser currentUser)
    {
        _currentUser = currentUser;
    }

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = CreateSetSessionCommand(connection, _currentUser);
        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default) =>
        await SetSessionAsync(connection, _currentUser, cancellationToken);

    /// <summary>Tells Postgres the current tenant and user again, on a connection opened before they changed.</summary>
    /// <param name="connection">The open connection.</param>
    /// <param name="currentUser">The current user, with its active tenant.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task completed once the connection uses the new values.</returns>
    internal static Task ApplyAsync(DbConnection connection, ICurrentUser currentUser, CancellationToken cancellationToken) =>
        SetSessionAsync(connection, currentUser, cancellationToken);

    private static async Task SetSessionAsync(
        DbConnection connection, ICurrentUser currentUser, CancellationToken cancellationToken)
    {
        await using var command = CreateSetSessionCommand(connection, currentUser);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static DbCommand CreateSetSessionCommand(DbConnection connection, ICurrentUser currentUser)
    {
        var command = connection.CreateCommand();
        command.CommandText = SetSessionSql;
        AddParameter(command, "tenant_id", currentUser.TenantId);
        AddParameter(command, "user_id", currentUser.UserId);
        return command;
    }

    private static void AddParameter(DbCommand command, string name, Guid? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value?.ToString() ?? string.Empty;
        command.Parameters.Add(parameter);
    }
}
