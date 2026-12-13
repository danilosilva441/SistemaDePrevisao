namespace PrevisaoFaturamento.Api.Infra;

public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string _logsDir;
    private readonly object _lock = new();

    public FileLoggerProvider(string logsDir)
    {
        _logsDir = logsDir;
        LimparLogsAntigos();
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(categoryName, _logsDir, _lock);

    public void Dispose() { }

    private void LimparLogsAntigos()
    {
        try
        {
            var arquivos = Directory.GetFiles(_logsDir, "erros-*.log")
                .OrderByDescending(f => f)
                .Skip(15);

            foreach (var arq in arquivos) File.Delete(arq);
        }
        catch { }
    }

    private sealed class FileLogger : ILogger
    {
        private readonly string _category;
        private readonly string _logsDir;
        private readonly object _lock;

        public FileLogger(string category, string logsDir, object syncLock)
        {
            _category = category;
            _logsDir = logsDir;
            _lock = syncLock;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;

            var linha = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{logLevel}] [{_category}] {formatter(state, exception)}";
            if (exception is not null)
                linha += Environment.NewLine + exception;

            var caminho = Path.Combine(_logsDir, $"erros-{DateTime.Now:yyyy-MM-dd}.log");

            lock (_lock)
            {
                try
                {
                    File.AppendAllText(caminho, linha + Environment.NewLine + Environment.NewLine);
                }
                catch { }
            }
        }
    }
}
