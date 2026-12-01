namespace Altinn.Register;

/// <summary>
/// Job names for register.
/// </summary>
internal static class JobNames
{
    /// <summary>
    /// Job name for system user import job.
    /// </summary>
    internal const string SystemUserImport = $"{LeaseNames.SystemUserImport}:systemuser";

    /// <summary>
    /// Job name for saga state cleanup job.
    /// </summary>
    internal const string SagaStateCleanup = "saga-state-cleanup";

    /// <summary>
    /// Job name for NPR import job.
    /// </summary>
    internal const string NprImport = LeaseNames.NprImport;

    /// <summary>
    /// Job name for the CCR import job.
    /// </summary>
    internal const string CcrImport = LeaseNames.CcrImport;

    /// <summary>
    /// Job name for SIRE import job.
    /// </summary>
    internal const string SireImport = LeaseNames.SireImport;
}
