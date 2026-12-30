namespace Application.Interfaces.Services;

/// <summary>The permissions kept in memory per user, which every permission check reads.</summary>
public interface IUserPolicyCache
{
    /// <summary>Call after a user's role or status, or the permissions of their role, were saved.</summary>
    Task ClearAsync(params IEnumerable<ulong> userIds);
}
