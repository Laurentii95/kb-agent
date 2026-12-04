namespace Backend.Application.Llm;

/// <summary>The outcome of the verification of a provider key.</summary>
public enum LlmKeyCheck
{
    /// <summary>The provider accepted the key.</summary>
    Valid = 1,

    /// <summary>The provider rejected the key: it is wrong, revoked or expired.</summary>
    Rejected = 2,

    /// <summary>The provider could not be reached or failed, so the key could not be verified.</summary>
    Unavailable = 3,
}
