namespace Backend.Application.Common.Jobs;

/// <summary>A job on the data of one tenant; it runs in that tenant, without a user.</summary>
public interface ITenantJob : IJob
{
    /// <summary>The tenant whose data the job works on.</summary>
    public Guid TenantId { get; }
}
