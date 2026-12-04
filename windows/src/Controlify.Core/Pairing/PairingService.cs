using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Controlify.Protocol;

namespace Controlify.Core.Pairing;

/// <summary>A short-lived window during which one new device may pair.</summary>
public sealed record PairingWindow(string Token, string Code, DateTimeOffset ExpiresAt);

public enum PairingCheck
{
    Accepted,
    Closed,
    Invalid,
    TooManyAttempts,
}

/// <summary>
/// Holds the single-use pairing secrets (QR token and 6-digit code).
/// A window closes on success, on expiry, or after <see cref="MaxAttempts"/> failures.
/// </summary>
public sealed class PairingService
{
    public const int MaxAttempts = 5;
    public static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(120);

    private readonly Lock _gate = new();
    private readonly TimeProvider _time;
    private PairingWindow? _window;
    private int _failures;

    public PairingService(TimeProvider time) => _time = time;

    /// <summary>Raised when a window opens or closes.</summary>
    public event EventHandler? StateChanged;

    /// <summary>Raised when a device paired successfully (argument: device name).</summary>
    public event EventHandler<string>? DevicePaired;

    public PairingWindow? Current
    {
        get
        {
            lock (_gate)
            {
                return IsOpenLocked() ? _window : null;
            }
        }
    }

    public PairingWindow Open(TimeSpan? duration = null)
    {
        var token = Base64Url.Encode(RandomNumberGenerator.GetBytes(32));
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        var window = new PairingWindow(token, code, _time.GetUtcNow() + (duration ?? DefaultDuration));
        lock (_gate)
        {
            _window = window;
            _failures = 0;
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
        return window;
    }

    public void Close()
    {
        bool changed;
        lock (_gate)
        {
            changed = _window is not null;
            _window = null;
        }

        if (changed)
        {
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Checks a secret and consumes the window if it matches. Constant-time comparison.</summary>
    public PairingCheck Consume(string secret)
    {
        ArgumentNullException.ThrowIfNull(secret);
        PairingCheck result;
        lock (_gate)
        {
            if (!IsOpenLocked())
            {
                return PairingCheck.Closed;
            }

            var window = _window!;
            if (Matches(secret, window.Token) || Matches(secret, window.Code))
            {
                _window = null;
                result = PairingCheck.Accepted;
            }
            else if (++_failures >= MaxAttempts)
            {
                _window = null;
                result = PairingCheck.TooManyAttempts;
            }
            else
            {
                return PairingCheck.Invalid;
            }
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
        return result;
    }

    internal void NotifyPaired(string deviceName) => DevicePaired?.Invoke(this, deviceName);

    private bool IsOpenLocked() => _window is not null && _time.GetUtcNow() < _window.ExpiresAt;

    private static bool Matches(string candidate, string expected) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(candidate), Encoding.UTF8.GetBytes(expected));
}
