namespace WingsToLight.Core.Network
{
    // Local Editor presentation metadata. This is not a game receipt, a wire
    // error contract, an authorization decision, or permission to discard pending.
    // Explicit numeric values also cross the source-linked Editor assembly as JSON.
    public enum LocalConnectionReason
    {
        None = 0,
        BackendUnavailable = 1,
        NetworkFailure = 2,
        Timeout = 3,
        AuthenticationFailed = 4,
        SessionReplaced = 5,
        VersionMismatch = 6,
        RequestConflict = 7,
        FixtureDenied = 8,
        FixtureBlocked = 9,
        BackendFailure = 10,
        HttpFailure = 11,
        InvalidResponse = 12,
        LocalConfiguration = 13,
        StorageUnavailable = 14,
        Cancelled = 15,
        UnknownFailure = 16
    }
}
