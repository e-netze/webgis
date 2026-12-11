using E.Standard.WebMapping.Core.Logging.Abstraction;

namespace E.Standard.WebMapping.Core.Tests;

public class UsernameLoggingTests
{
    [Theory]
    [InlineData(UsernameLoggingMode.Domain, "user123@Example.com", "example.com")]
    [InlineData(UsernameLoggingMode.Domain, @"nt-user::DOM\max", "nt-user::dom")]
    [InlineData(UsernameLoggingMode.Domain, "subscriber::max", "subscriber::")]
    [InlineData(UsernameLoggingMode.Domain, "max", null)]
    [InlineData(UsernameLoggingMode.Domain, "@example.com", null)]
    [InlineData(UsernameLoggingMode.Masked, "user123@example.com", "*@example.com")]
    [InlineData(UsernameLoggingMode.Masked, @"nt-user::DOM\max", @"nt-user::dom\*")]
    [InlineData(UsernameLoggingMode.Masked, @"DOM\max@x.com", @"dom\*")]
    [InlineData(UsernameLoggingMode.Masked, "max", "*")]
    [InlineData(UsernameLoggingMode.Masked, "subscriber::max", "subscriber::*")]
    [InlineData(UsernameLoggingMode.Partial, "user123@example.com", "us***@example.com")]
    [InlineData(UsernameLoggingMode.Partial, "ab@example.com", "***@example.com")]
    [InlineData(UsernameLoggingMode.Partial, @"nt-user::DOM\max", @"nt-user::dom\ma***")]
    [InlineData(UsernameLoggingMode.Prefix, @"nt-user::DOM\max", "nt-user::")]
    [InlineData(UsernameLoggingMode.Prefix, "user123@example.com", null)]
    public void Apply_ReturnsExpected(UsernameLoggingMode mode, string username, string? expected)
    {
        Assert.Equal(expected, UsernameLogging.Apply(mode, username));
    }

    [Fact]
    public void Apply_DomainHash_UsesHashOfWholeUsername()
    {
        Assert.Equal(UsernameLogging.Hash("max@example.com") + "@example.com",
            UsernameLogging.Apply(UsernameLoggingMode.DomainHash, "Max@Example.com"));
        Assert.Equal("subscriber::" + UsernameLogging.Hash("subscriber::max"),
            UsernameLogging.Apply(UsernameLoggingMode.DomainHash, "subscriber::max"));
    }
}
