namespace Hexalith.Tenants.Configuration;

/// <summary>
/// Configures the DAPR state store component name used by Tenants read-model projections and queries.
/// Bound from <c>EventStore:Projections:ReadModelStateStoreName</c>, defaulting to <c>"statestore"</c>
/// when unset so existing single-store consumers stay additive-compatible.
/// </summary>
public sealed class TenantReadModelStorageOptions
{
    /// <summary>Gets the configuration key for the read-model DAPR state store name.</summary>
    public const string ConfigurationKey = "EventStore:Projections:ReadModelStateStoreName";

    /// <summary>Gets the default DAPR state store name when no override is configured.</summary>
    public const string DefaultStateStoreName = "statestore";

    /// <summary>Gets or sets the configured DAPR state store component name.</summary>
    public string ReadModelStateStoreName { get; set; } = DefaultStateStoreName;

    /// <summary>
    /// Resolves and validates a configured read-model state store name.
    /// Falls back to <see cref="DefaultStateStoreName"/> when unset (<see langword="null"/> or empty)
    /// and rejects whitespace-only overrides cleanly.
    /// </summary>
    /// <param name="configuredValue">The raw configured store name, if any.</param>
    /// <returns>The validated store name.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="configuredValue"/> is whitespace-only.</exception>
    public static string Resolve(string? configuredValue)
    {
        if (configuredValue is null || configuredValue.Length == 0)
        {
            return DefaultStateStoreName;
        }

        string trimmed = configuredValue.Trim();
        if (trimmed.Length == 0)
        {
            throw new ArgumentException(
                $"Configuration '{ConfigurationKey}' must not be whitespace-only.",
                nameof(configuredValue));
        }

        return trimmed;
    }
}
