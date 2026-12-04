using Controlify.Core.Pairing;
using Microsoft.Extensions.Time.Testing;

namespace Controlify.Tests;

public class PairingServiceTests
{
    private readonly FakeTimeProvider _time = new();

    [Fact]
    public void Closed_by_default() => Assert.Equal(PairingCheck.Closed, new PairingService(_time).Consume("123456"));

    [Fact]
    public void Token_and_code_are_single_use()
    {
        var service = new PairingService(_time);
        var window = service.Open();
        Assert.Matches("^[0-9]{6}$", window.Code);
        Assert.Equal(PairingCheck.Accepted, service.Consume(window.Code));
        Assert.Equal(PairingCheck.Closed, service.Consume(window.Token));
    }

    [Fact]
    public void Expires()
    {
        var service = new PairingService(_time);
        var window = service.Open(TimeSpan.FromSeconds(10));
        _time.Advance(TimeSpan.FromSeconds(11));
        Assert.Null(service.Current);
        Assert.Equal(PairingCheck.Closed, service.Consume(window.Token));
    }

    [Fact]
    public void Closes_after_too_many_attempts()
    {
        var service = new PairingService(_time);
        var window = service.Open();
        for (var i = 1; i < PairingService.MaxAttempts; i++)
        {
            Assert.Equal(PairingCheck.Invalid, service.Consume("000000x"));
        }

        Assert.Equal(PairingCheck.TooManyAttempts, service.Consume("000000x"));
        Assert.Equal(PairingCheck.Closed, service.Consume(window.Code));
    }
}
