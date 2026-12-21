using NZFTC_EmployeeSystem;
using Xunit;

public class LoginThrottleTests
{
    private static readonly DateTime Start = new DateTime(2026, 1, 1, 9, 0, 0);

    [Fact]
    public void FourWrongPasswordsDoNotLock()
    {
        var throttle = new LoginThrottle();
        for (int i = 0; i < 4; i++) throttle.RecordFailure(Start);
        Assert.False(throttle.IsLocked(Start));
    }

    [Fact]
    public void FiveWrongPasswordsLockFor30Seconds()
    {
        var throttle = new LoginThrottle();
        for (int i = 0; i < 5; i++) throttle.RecordFailure(Start);

        Assert.True(throttle.IsLocked(Start.AddSeconds(29)));
        Assert.Equal(TimeSpan.FromSeconds(10), throttle.TimeLeft(Start.AddSeconds(20)));
        Assert.False(throttle.IsLocked(Start.AddSeconds(30)));
    }

    [Fact]
    public void CountStartsAgainAfterTheLockEnds()
    {
        var throttle = new LoginThrottle();
        for (int i = 0; i < 5; i++) throttle.RecordFailure(Start);

        var later = Start.AddSeconds(31);
        throttle.RecordFailure(later);
        Assert.False(throttle.IsLocked(later));
    }

    [Fact]
    public void CorrectPasswordClearsTheCount()
    {
        var throttle = new LoginThrottle();
        for (int i = 0; i < 4; i++) throttle.RecordFailure(Start);
        throttle.RecordSuccess();
        throttle.RecordFailure(Start);
        Assert.False(throttle.IsLocked(Start));
    }
}
