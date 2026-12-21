using System;

namespace NZFTC_EmployeeSystem
{
    // Slows down password guessing on the sign-in window. After 5 wrong
    // attempts in a row, sign-in is locked for 30 seconds. A correct sign-in
    // clears the count.
    public class LoginThrottle
    {
        public const int MaxAttempts = 5;
        public static readonly TimeSpan LockTime = TimeSpan.FromSeconds(30);

        private int _failures;
        private DateTime? _lockedUntil;

        public bool IsLocked(DateTime now) => _lockedUntil.HasValue && now < _lockedUntil.Value;

        public TimeSpan TimeLeft(DateTime now) =>
            IsLocked(now) ? _lockedUntil!.Value - now : TimeSpan.Zero;

        public void RecordFailure(DateTime now)
        {
            if (_lockedUntil.HasValue && now >= _lockedUntil.Value)
            {
                _lockedUntil = null;
                _failures = 0;
            }

            _failures++;
            if (_failures >= MaxAttempts)
                _lockedUntil = now + LockTime;
        }

        public void RecordSuccess()
        {
            _failures = 0;
            _lockedUntil = null;
        }
    }
}
