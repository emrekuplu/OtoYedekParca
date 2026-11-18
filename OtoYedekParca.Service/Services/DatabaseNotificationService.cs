using System;
using System.Data;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;
using OtoYedekParca.Service.Interfaces;

namespace OtoYedekParca.Service.Services;

public class DatabaseNotificationService : IDatabaseNotificationService, IDisposable
{
    private readonly string _connectionString;
    private readonly ILogger<DatabaseNotificationService> _logger;
    private readonly object _lockObj = new();
    private NpgsqlConnection? _connection;
    private CancellationTokenSource? _debounceCts;
    private CancellationTokenSource? _listenerCts;
    private readonly int _debounceMilliseconds = 300;
    private bool _isListening;
    private bool _hasConnectedBefore;
    private const string ChannelName = "parca_degisim_kanali";

    public event EventHandler<string>? OnVeriDegisti;

    public DatabaseNotificationService(IConfiguration configuration, ILogger<DatabaseNotificationService> logger)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string not found.");
        var builder = new NpgsqlConnectionStringBuilder(connStr)
        {
            Pooling = false,
            KeepAlive = 30
        };
        _connectionString = builder.ConnectionString;
        _logger = logger;
    }

    public Task StartListeningAsync()
    {
        if (_isListening) return Task.CompletedTask;

        _listenerCts = new CancellationTokenSource();
        _isListening = true;

        _ = Task.Run(async () =>
        {
            await ReconnectAndListenAsync(_listenerCts.Token);

            while (!_listenerCts.Token.IsCancellationRequested)
            {
                try
                {
                    // Gelen bildirimi ağ soketinden anında yakalayan kritik satır:
                    if (_connection != null)
                    {
                        await _connection.WaitAsync(_listenerCts.Token);
                    }
                    else
                    {
                        await Task.Delay(1000, _listenerCts.Token);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    if (_listenerCts.Token.IsCancellationRequested) break;
                    _logger.LogError(ex, "Veritabanı dinleme bağlantısı koptu. 2 saniye sonra tekrar bağlanılacak.");
                    
                    try { await Task.Delay(2000, _listenerCts.Token); } catch { break; }
                    await ReconnectAndListenAsync(_listenerCts.Token);
                }
            }
        }, _listenerCts.Token);
        
        return Task.CompletedTask;
    }

    private async Task ReconnectAndListenAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (_connection != null)
                {
                    _connection.Notification -= OnNotification;
                    await _connection.DisposeAsync();
                }

                _connection = new NpgsqlConnection(_connectionString);
                _connection.Notification += OnNotification;
                await _connection.OpenAsync(cancellationToken);

                using var cmd = new NpgsqlCommand($"LISTEN {ChannelName};", _connection);
                await cmd.ExecuteNonQueryAsync(cancellationToken);

                var isReconnect = _hasConnectedBefore;
                _hasConnectedBefore = true;

                _logger.LogInformation("PostgreSQL veritabanı dinlenmeye başlandı: {ChannelName}", ChannelName);

                if (isReconnect)
                {
                    try
                    {
                        OnVeriDegisti?.Invoke(this, "reconnect");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Yeniden bağlanma sonrası senkronizasyon bildirimi tetiklenirken hata oluştu.");
                    }
                }

                break;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Yeniden bağlanma başarısız oldu. 5 saniye sonra tekrar denenecek.");
                try { await Task.Delay(5000, cancellationToken); } catch { break; }
            }
        }
    }

    private void OnNotification(object sender, NpgsqlNotificationEventArgs e)
    {
        try
        {
            // Gelen bildirimi (örneğin ID veya JSON payload) string olarak alıyoruz
            string payload = e?.Payload ?? string.Empty;
            _logger.LogInformation("PostgreSQL veritabanı bildirimi alındı. Kanal: {Channel}, Payload: {Payload}", e?.Channel, payload);

            // JSON formatında ise doğrulama yap (geçersiz JSON bile olsa asla crash olmasın)
            if (!string.IsNullOrWhiteSpace(payload) && (payload.TrimStart().StartsWith("{") || payload.TrimStart().StartsWith("[")))
            {
                try
                {
                    using var jsonDoc = JsonDocument.Parse(payload);
                    _logger.LogDebug("Bildirim payload'ı geçerli JSON formatında.");
                }
                catch (JsonException jsonEx)
                {
                    _logger.LogWarning(jsonEx, "Gelen bildirim payload'ı JSON olarak ayrıştırılamadı, ham metin olarak devam edilecek: {Payload}", payload);
                }
            }

            lock (_lockObj)
            {
                try
                {
                    _debounceCts?.Cancel();
                    _debounceCts?.Dispose();
                }
                catch { }

                _debounceCts = new CancellationTokenSource();
                var token = _debounceCts.Token;

                Task.Delay(_debounceMilliseconds, token).ContinueWith(t =>
                {
                    if (t.IsCompletedSuccessfully && !token.IsCancellationRequested)
                    {
                        try
                        {
                            OnVeriDegisti?.Invoke(this, payload);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "OnVeriDegisti olay dinleyicisi çalışırken hata oluştu. Payload: {Payload}", payload);
                        }
                    }
                }, token, TaskContinuationOptions.None, TaskScheduler.Default);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OnNotification işlenirken beklenmeyen hata oluştu. Uygulama çalışmaya devam ediyor.");
        }
    }

    public void StopListening()
    {
        _isListening = false;
        _listenerCts?.Cancel();
        _connection?.Close();
    }

    public void Dispose()
    {
        StopListening();
        lock (_lockObj)
        {
            _debounceCts?.Dispose();
        }
        _listenerCts?.Dispose();
        _connection?.Dispose();
    }
}
