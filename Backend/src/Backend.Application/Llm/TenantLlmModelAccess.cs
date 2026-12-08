using Backend.Application.Common.Abstractions;
using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Llm;

/// <summary>Reads the models the active tenant, and each of its users, can use.</summary>
public static class TenantLlmModelAccess
{
    /// <summary>Reads the models of the catalog the active tenant can use, with its default model when usable.</summary>
    /// <param name="dbContext">The data of the active tenant.</param>
    /// <param name="catalog">The models of the catalog.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The usable models and the default model; none when the tenant cannot be read.</returns>
    public static Task<TenantLlmModels> UsableLlmModelsAsync(
        this IAppDbContext dbContext, IEnumerable<LlmModelOptions> catalog, CancellationToken cancellationToken) =>
        UsableAsync(dbContext, catalog, cancellationToken);


    /// <summary>
    /// Reads the models of the catalog a user of the active tenant can use: those of the tenant their access allows;
    /// every one for the owner and for a member without restrictions.
    /// </summary>
    /// <param name="dbContext">The data of the active tenant.</param>
    /// <param name="userId">The user.</param>
    /// <param name="catalog">The models of the catalog.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The models the user can use, with the default model among them.</returns>
    public static async Task<TenantLlmModels> AccessibleLlmModelsAsync(
        this IAppDbContext dbContext, Guid userId, IEnumerable<LlmModelOptions> catalog, CancellationToken cancellationToken)
    {
        var models = await UsableAsync(dbContext, catalog, cancellationToken);
        var access = await dbContext.Memberships
            .Where(membership => membership.UserId == userId && membership.Role != TenantRole.Owner)
            .Join(dbContext.MemberLlmAccesses, membership => membership.Id, access => access.MembershipId, (_, access) => access)
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);
        return access is null ? models : models.AllowedBy(access);
    }

    private static async Task<TenantLlmModels> UsableAsync(
        IAppDbContext dbContext, IEnumerable<LlmModelOptions> catalog, CancellationToken cancellationToken)
    {
        var tenant = await dbContext.Tenants.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (tenant is null)
        {
            return new TenantLlmModels([], defaultModelId: null);
        }

        var keyProviders = await dbContext.TenantLlmKeys.Select(key => key.Provider).ToListAsync(cancellationToken);
        var usable = UsableLlmModels.Usable(catalog, keyProviders, tenant.EnabledLlmModelIds);
        var defaultModelId = usable.Any(model => model.Id == tenant.DefaultLlmModelId) ? tenant.DefaultLlmModelId : null;
        return new TenantLlmModels(usable, defaultModelId);
    }
}
