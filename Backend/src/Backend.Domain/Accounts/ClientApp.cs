namespace Backend.Domain.Accounts;

/// <summary>The app a request comes from, which the links of its emails lead back to.</summary>
public enum ClientApp : short
{
    /// <summary>The app of the users of the documents and of the agent.</summary>
    Web = 1,

    /// <summary>The administration app of the tenants, where sign-up happens.</summary>
    Admin = 2,
}
