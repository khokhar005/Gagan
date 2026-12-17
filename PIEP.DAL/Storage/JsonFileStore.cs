using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PIEP.DAL.Storage;

/// <summary>
/// Thread-safe JSON file persistence store backed by SemaphoreSlim and System.Text.Json.
/// Uses atomic temp-file replacement to prevent file corruption under concurrent writes.
/// </summary>
public class JsonFileStore<T>
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> FileLocks =
        new(StringComparer.OrdinalIgnoreCase);

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _filePath;
    private readonly SemaphoreSlim _semaphore;

    public string FilePath => _filePath;

    public JsonFileStore(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path must not be empty.", nameof(filePath));

        _filePath = Path.GetFullPath(filePath);
        _semaphore = FileLocks.GetOrAdd(_filePath, _ => new SemaphoreSlim(1, 1));

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    public bool Exists() => File.Exists(_filePath);

    public async Task<List<T>> ReadAllAsync(CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadInternalAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task WriteAllAsync(List<T> items, CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await WriteInternalAsync(items, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// Executes an atomic read-modify-write cycle inside the per-file SemaphoreSlim lock.
    /// </summary>
    public async Task<TResult> MutateAsync<TResult>(
        Func<List<T>, TResult> mutator,
        CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var items = await ReadInternalAsync(cancellationToken).ConfigureAwait(false);
            var result = mutator(items);
            await WriteInternalAsync(items, cancellationToken).ConfigureAwait(false);
            return result;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    /// <summary>
    /// Seeds the JSON store atomically only if the backing file does not yet exist.
    /// </summary>
    public async Task<bool> SeedIfMissingAsync(
        Func<List<T>> seedFactory,
        CancellationToken cancellationToken = default)
    {
        await _semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (File.Exists(_filePath))
            {
                return false;
            }

            var initialData = seedFactory();
            await WriteInternalAsync(initialData, cancellationToken).ConfigureAwait(false);
            return true;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task<List<T>> ReadInternalAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            return new List<T>();
        }

        await using var stream = new FileStream(
            _filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 4096,
            useAsync: true);

        if (stream.Length == 0)
        {
            return new List<T>();
        }

        var items = await JsonSerializer
            .DeserializeAsync<List<T>>(stream, SerializerOptions, cancellationToken)
            .ConfigureAwait(false);

        return items ?? new List<T>();
    }

    private async Task WriteInternalAsync(List<T> items, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempFile = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (var stream = new FileStream(
                tempFile,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                useAsync: true))
            {
                await JsonSerializer
                    .SerializeAsync(stream, items, SerializerOptions, cancellationToken)
                    .ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            File.Move(tempFile, _filePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                try { File.Delete(tempFile); } catch { /* best-effort cleanup */ }
            }
        }
    }
}
