namespace Bluewater.Infra.Options;

public class SeedingOptions
{
    // When true, seeds the full development dataset (fake members, equipment, news, etc.)
    // even outside the Development environment. Useful for spinning up demo environments.
    public bool ForceDevelopmentSeed { get; set; }

    // Password for the admin user created by the development seed. Falls back to "admin" when unset,
    // which only satisfies the relaxed password rules of the Development environment, so set this
    // when using ForceDevelopmentSeed elsewhere. The production seed generates its own password.
    public string? AdminPassword { get; set; }
}
