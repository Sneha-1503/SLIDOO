namespace Slidoo
{
    /// <summary>Device changes win; a clean or unchanged device can restore remote progress.</summary>
    public static class CloudSavePolicy
    {
        public static bool ShouldRestore(string local, string baseline, bool pristine, string remote)
            => !string.IsNullOrEmpty(remote) && (pristine || local == baseline);
    }
}
