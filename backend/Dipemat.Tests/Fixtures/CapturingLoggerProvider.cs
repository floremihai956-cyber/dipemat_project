using System.Collections.Concurrent;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Dipemat.Tests.Fixtures;

public sealed record LogEntry(string Category, LogLevel Level, string Message, string Everything);

/// <summary>Keeps everything a log sink could write: message, structured values, scopes and exception.</summary>
public sealed class CapturingLoggerProvider : ILoggerProvider, ISupportExternalScope
{
    private readonly ConcurrentQueue<LogEntry> _entries = new();
    private IExternalScopeProvider _scopes = new LoggerExternalScopeProvider();

    public IReadOnlyList<LogEntry> Entries => [.. _entries];

    /// <summary>All captured text, for "this secret appears nowhere" assertions.</summary>
    public string AllText => string.Join('\n', _entries.Select(entry => entry.Everything));

    public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);

    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopes = scopeProvider;

    public void Dispose()
    {
    }

    private static void Append(StringBuilder text, object? value)
    {
        text.Append(' ').Append(value);
        if (value is IEnumerable<KeyValuePair<string, object?>> pairs)
        {
            foreach (var pair in pairs)
            {
                text.Append(' ').Append(pair.Key).Append('=').Append(pair.Value);
            }
        }
    }

    private sealed class Logger(CapturingLoggerProvider owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => owner._scopes.Push(state);

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var message = formatter(state, exception);
            var everything = new StringBuilder($"{category} {logLevel} {message}");
            Append(everything, state);
            owner._scopes.ForEachScope((scope, text) => Append(text, scope), everything);
            everything.Append(' ').Append(exception);

            owner._entries.Enqueue(new LogEntry(category, logLevel, message, everything.ToString()));
        }
    }
}
