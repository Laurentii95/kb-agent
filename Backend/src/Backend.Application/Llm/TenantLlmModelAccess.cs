using Backend.Application.Common.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Llm;

/// <summary>Reads the models the active tenant can use.</summary>
public static class TenantLlmModelAccess
{
    /// <summary>Reads the models of the catalog the active tenant can use, with its default model when usable.</summary>
    /// <param name="dbContext">The data of the active tenant.</param>
    /// <param name="catalog">The models of the catalog.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The usable models and the default model; none when the tenant cannot be read.</returns>
    public static async Task<TenantLlmModels> UsableLlmModelsAsync(
        this IAppDbContext dbContext, IEnumerable<LlmModelOptions> catalog, CancellationToken cancellationToken)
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
