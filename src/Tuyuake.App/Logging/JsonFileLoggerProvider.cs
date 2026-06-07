using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace DropDownTerminal.App.Logging;

public sealed class JsonFileLoggerProvider : ILoggerProvider
{
    private readonly object _gate = new();
    private readonly string _logFilePath;

    public JsonFileLoggerProvider(string logFilePath)
    {
        _logFilePath = logFilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(_logFilePath)!);
    }

    public ILogger CreateLogger(string categoryName) => new JsonFileLogger(categoryName, _logFilePath, _gate);

    public void Dispose()
    {
    }

    private sealed class JsonFileLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly object _gate;
        private readonly string _logFilePath;

        public JsonFileLogger(string categoryName, string logFilePath, object gate)
        {
            _categoryName = categoryName;
            _logFilePath = logFilePath;
            _gate = gate;
        }

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var payload = new
            {
                timestamp = DateTimeOffset.UtcNow,
                level = logLevel.ToString(),
                category = _categoryName,
                eventId = eventId.Id,
                message = formatter(state, exception),
                exception = exception?.ToString()
            };

            var line = JsonSerializer.Serialize(payload);
            lock (_gate)
            {
                File.AppendAllText(_logFilePath, line + Environment.NewLine);
            }
        }
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();

        public void Dispose()
        {
        }
    }
}
