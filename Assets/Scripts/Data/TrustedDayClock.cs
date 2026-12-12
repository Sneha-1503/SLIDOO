using System;
using System.Globalization;

namespace Slidoo
{
    // Never consults the device wall clock or timezone. Samples are session-only.
    public sealed class TrustedDayClock
    {
        public const double MaxAgeSeconds = 900;
        private DateTimeOffset sample;
        private double sampledAt;
        private bool verified;
        public string LastDay { get; private set; } = "";
        public void Invalidate() => verified = false;
        public bool Accept(string timestamp, double monotonicSeconds)
        {
            if (!DateTimeOffset.TryParse(timestamp, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var utc)) return false;
            sample = utc; sampledAt = monotonicSeconds; verified = true;
            LastDay = utc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return true;
        }
        public bool TryDay(double monotonicSeconds, out string day)
        {
            day = LastDay;
            double elapsed = monotonicSeconds - sampledAt;
            if (!verified || elapsed < 0 || elapsed >= MaxAgeSeconds) return false;
            // Crossing midnight requires a NEW server response, never a locally predicted reset.
            return sample.AddSeconds(elapsed).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) == LastDay;
        }
    }
}
