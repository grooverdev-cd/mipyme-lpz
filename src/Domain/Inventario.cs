namespace MiPymes.Domain;

public enum TipoMovimiento
{
    Entrada,
    Salida
}

public sealed record Movimiento(int ProductoId, TipoMovimiento Tipo, int Cantidad);

public sealed record Existencia(int Id, string Nombre, int Minimo, long Saldo)
{
    public long Brecha => Math.Max(0, Minimo - Saldo);

    public bool Admite(Movimiento movimiento) =>
        movimiento.Tipo == TipoMovimiento.Entrada || Saldo >= movimiento.Cantidad;
}

