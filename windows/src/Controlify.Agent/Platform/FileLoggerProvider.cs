using System.Globalization;
using Microsoft.Extensions.Logging;

namespace Controlify.Agent.Platform;

/// <summary>Tiny rolling file logger (1 MB, one backup) so the agent stays dependency-free and lightweight.</summary>
internal sealed class FileLoggerProvider(string directory, LogLevel minimum) : ILoggerProvider
{
    private const long MaxBytes = 1024 * 1024;
    private readonly Lock _gate = new();
    private readonly string _file = Path.Combine(directory, "agent.log");

    public LogLevel Minimum { get; } = minimum;

    public string FilePath => _file;

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    public void Dispose()
    {
    }

    private void Write(LogLevel level, string category, string message, Exception? exception)
    {
        var line = string.Create(CultureInfo.InvariantCulture,
            $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff} [{level.ToString()[..4].ToUpperInvariant()}] {category.Split('.')[^1]}: {message}{(exception is null ? string.Empty : Environment.NewLine + exception)}{Environment.NewLine}");
        lock (_gate)
        {
            try
            {
                if (File.Exists(_file) && new FileInfo(_file).Length > MaxBytes)
                {
                    File.Move(_file, _file + ".1", overwrite: true);
                }

                File.AppendAllText(_file, line);
            }
            catch (IOException)
            {
                // Logging must never take the agent down.
            }
        }
    }

    private sealed class FileLogger(FileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= provider.Minimum && logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                provider.Write(logLevel, category, formatter(state, exception), exception);
            }
        }
    }
}
