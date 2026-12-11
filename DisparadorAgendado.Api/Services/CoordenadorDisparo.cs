namespace DisparadorAgendado.Api.Services;

public sealed class CoordenadorDisparo : IDisposable
{
    private readonly SemaphoreSlim semaforo = new(1, 1);

    public async Task<T> ExecutarExclusivoAsync<T>(
        Func<CancellationToken, Task<T>> operacao,
        CancellationToken ct)
    {
        await semaforo.WaitAsync(ct);
        try
        {
            return await operacao(ct);
        }
        finally
        {
            semaforo.Release();
        }
    }

    public void Dispose() => semaforo.Dispose();
}
