namespace Controlify.Core.Hosting;

/// <summary>Stable identity of this agent installation (survives restarts and IP changes).</summary>
public sealed record AgentIdentity(string Id, DateTimeOffset CreatedAt)
{
    public static AgentIdentity LoadOrCreate(AgentPaths paths, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(time);
        var existing = JsonFile.Read<AgentIdentity>(paths.IdentityFile);
        if (existing is not null && Guid.TryParse(existing.Id, out _))
        {
            return existing;
        }

        var created = new AgentIdentity(Guid.NewGuid().ToString(), time.GetUtcNow());
        JsonFile.Write(paths.IdentityFile, created);
        return created;
    }
}
