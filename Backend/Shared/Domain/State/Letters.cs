namespace WingsToLight.Domain.State
{
    /// <summary>Tidying the mailbox (S51 §4): only letters whose gift is already taken go away.</summary>
    public static class Letters
    {
        public const string TidyEndpoint = "mail.delete_read";

        internal static string Tidy(IslandState s) => s.Mail.RemoveAll(m => m.ClaimedAt != null) == 0 ? "NOT_READY" : null;
    }
}
