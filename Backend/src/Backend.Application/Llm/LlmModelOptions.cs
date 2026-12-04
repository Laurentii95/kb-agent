using System.ComponentModel.DataAnnotations;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;

namespace Backend.Application.Llm;

/// <summary>A model of the catalog: who serves it, what it is for, and its prices for cost estimates.</summary>
public sealed class LlmModelOptions
{
    private const double MaxPrice = 10_000;

    /// <summary>The identifier of the model in kb-agent, stored in the settings of the tenants.</summary>
    [Required, StringLength(Tenant.LlmModelIdMaxLength)]
    public string Id { get; init; } = default!;

    /// <summary>The provider that serves the model.</summary>
    [EnumDataType(typeof(LlmProvider))]
    public LlmProvider Provider { get; init; }

    /// <summary>The identifier of the model in the API of its provider.</summary>
    [Required]
    public string ModelId { get; init; } = default!;

    /// <summary>The product name of the model, shown as it is in every language.</summary>
    [Required]
    public string DisplayName { get; init; } = default!;

    /// <summary>What the model is for, from the fastest to the most capable.</summary>
    [EnumDataType(typeof(LlmModelCategory))]
    public LlmModelCategory Category { get; init; }

    /// <summary>The price of one million input tokens, in US dollars.</summary>
    [Range(0, MaxPrice)]
    public decimal InputPricePerMillionTokens { get; init; }

    /// <summary>The price of one million output tokens, in US dollars.</summary>
    [Range(0, MaxPrice)]
    public decimal OutputPricePerMillionTokens { get; init; }

    /// <summary>The price of one million input tokens written to the prompt cache, in US dollars.</summary>
    [Range(0, MaxPrice)]
    public decimal CacheWritePricePerMillionTokens { get; init; }

    /// <summary>The price of one million input tokens read from the prompt cache, in US dollars.</summary>
    [Range(0, MaxPrice)]
    public decimal CacheReadPricePerMillionTokens { get; init; }
}
