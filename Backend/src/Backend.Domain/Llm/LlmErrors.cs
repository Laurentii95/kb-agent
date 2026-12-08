using Backend.Domain.Common;

namespace Backend.Domain.Llm;

/// <summary>The errors of the LLM settings use cases.</summary>
public static class LlmErrors
{
    public const string ProviderInvalidCode = "llm.provider_invalid";

    /// <summary>The category is not one of the categories of the catalog.</summary>
    public const string CategoryInvalidCode = "llm.category_invalid";

    public const string ApiKeyInvalidCode = "llm.api_key_invalid";

    /// <summary>The provider rejected the key: it is wrong, revoked or expired.</summary>
    public const string ApiKeyRejectedCode = "llm.api_key_rejected";

    /// <summary>The owner did not confirm the key belongs to a paid project, required by the provider.</summary>
    public const string PaidTierUnconfirmedCode = "llm.paid_tier_unconfirmed";

    /// <summary>The model is not in the catalog, or its provider has no key in the tenant.</summary>
    public const string ModelUnavailableCode = "llm.model_unavailable";

    /// <summary>Models are enabled, but none of them is chosen as the default model.</summary>
    public const string DefaultModelRequiredCode = "llm.default_model_required";

    /// <summary>The default model is not one of the enabled models.</summary>
    public const string DefaultModelNotEnabledCode = "llm.default_model_not_enabled";

    /// <summary>The monthly usage limit is negative, too large or has more than two decimals.</summary>
    public const string UsageLimitInvalidCode = "llm.usage_limit_invalid";

    /// <summary>Only the owners and the administrators of the tenant read and change the LLM settings.</summary>
    public static readonly Error SettingsForbidden = Error.Forbidden("llm.settings_forbidden");

    /// <summary>Only the owners of the tenant set and remove the keys of the providers.</summary>
    public static readonly Error KeysForbidden = Error.Forbidden("llm.keys_forbidden");

    /// <summary>The tenant has no key of the provider.</summary>
    public static readonly Error KeyNotFound = Error.NotFound("llm.key_not_found");

    /// <summary>The provider could not be reached to verify the key: the caller tries again later.</summary>
    public static readonly Error ProviderUnavailable = Error.Failure("llm.provider_unavailable");

    /// <summary>Creates the error of a key the provider rejected, reported on the key field.</summary>
    /// <param name="field">The field holding the key.</param>
    /// <returns>A validation error.</returns>
    public static Error ApiKeyRejected(string field) => Error.Validation([new FieldError(field, ApiKeyRejectedCode)]);

    /// <summary>Creates the error of a model the tenant cannot use, reported on the model field.</summary>
    /// <param name="field">The field holding the model.</param>
    /// <returns>A validation error.</returns>
    public static Error ModelUnavailable(string field) => Error.Validation([new FieldError(field, ModelUnavailableCode)]);
}
