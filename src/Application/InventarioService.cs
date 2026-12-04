using MiPymes.Domain;

namespace MiPymes.Application;

public enum EstadoMovimiento
{
    Registrado,
    ProductoInexistente,
    SaldoInsuficiente
}

public sealed record MovimientoRegistrado(
    long Id, int ProductoId, string Tipo, int Cantidad, long Saldo);

public sealed record ResultadoMovimiento(
    EstadoMovimiento Estado, MovimientoRegistrado? Registro = null);

public interface IInventarioStore
{
    Task<Existencia?> ConsultarAsync(int productoId, CancellationToken ct);
    Task<IReadOnlyList<Existencia>> ListarAsync(CancellationToken ct);
    Task<ResultadoMovimiento> RegistrarAsync(Movimiento movimiento, CancellationToken ct);
    Task<Existencia?> CambiarMinimoAsync(int productoId, int minimo, CancellationToken ct);
    Task<string> ConsultarVersionAsync(CancellationToken ct);
}

public sealed class InventarioService(IInventarioStore store)
{
    public Task<Existencia?> ConsultarAsync(int productoId, CancellationToken ct) =>
        store.ConsultarAsync(productoId, ct);

    public Task<IReadOnlyList<Existencia>> ListarAsync(CancellationToken ct) =>
        store.ListarAsync(ct);

    public async Task<IReadOnlyList<Existencia>> ConsultarAlertasAsync(CancellationToken ct)
    {
        var existencias = await store.ListarAsync(ct);
        return existencias.Where(item => item.Brecha > 0)
            .OrderByDescending(item => item.Brecha)
            .ThenBy(item => item.Id)
            .ToArray();
    }

    public Task<ResultadoMovimiento> RegistrarAsync(Movimiento movimiento, CancellationToken ct) =>
        store.RegistrarAsync(movimiento, ct);

    public Task<Existencia?> CambiarMinimoAsync(int productoId, int minimo, CancellationToken ct) =>
        store.CambiarMinimoAsync(productoId, minimo, ct);

    public Task<string> ConsultarVersionAsync(CancellationToken ct) =>
        store.ConsultarVersionAsync(ct);
}

