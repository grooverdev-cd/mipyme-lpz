using MiPymes.Application;
using MiPymes.Domain;
using Npgsql;
using NpgsqlTypes;

namespace MiPymes.Infrastructure;

public sealed class PostgresInventarioStore(
    string host, string database, string username, string password)
    : IInventarioStore, IAsyncDisposable
{
    private readonly NpgsqlDataSource _data = NpgsqlDataSource.Create(
        new NpgsqlConnectionStringBuilder
        {
            Host = host,
            Database = database,
            Username = username,
            Password = password
        }.ConnectionString);

    public async Task<Existencia?> ConsultarAsync(int productoId, CancellationToken ct)
    {
        await using var connection = await _data.OpenConnectionAsync(ct);
        var items = await LeerExistenciasAsync(connection, null, productoId, ct);
        return items.SingleOrDefault();
    }

    public async Task<IReadOnlyList<Existencia>> ListarAsync(CancellationToken ct)
    {
        await using var connection = await _data.OpenConnectionAsync(ct);
        return await LeerExistenciasAsync(connection, null, null, ct);
    }

    public async Task<ResultadoMovimiento> RegistrarAsync(Movimiento movimiento, CancellationToken ct)
    {
        await using var connection = await _data.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);

        // Todos los movimientos de un mismo producto toman este bloqueo antes de leer el saldo.
        await using var bloqueo = new NpgsqlCommand(
            "SELECT id FROM productos WHERE id = @id FOR UPDATE", connection, transaction);
        bloqueo.Parameters.AddWithValue("id", movimiento.ProductoId);
        if (await bloqueo.ExecuteScalarAsync(ct) is null)
            return new(EstadoMovimiento.ProductoInexistente);

        var items = await LeerExistenciasAsync(connection, transaction, movimiento.ProductoId, ct);
        var existencia = items.Single();
        if (!existencia.Admite(movimiento))
            return new(EstadoMovimiento.SaldoInsuficiente);

        var tipo = movimiento.Tipo == TipoMovimiento.Entrada ? "entrada" : "salida";
        await using var insert = new NpgsqlCommand("""
            INSERT INTO movimientos (producto_id, tipo, cantidad)
            VALUES (@producto, @tipo, @cantidad)
            RETURNING id
            """, connection, transaction);
        insert.Parameters.AddWithValue("producto", movimiento.ProductoId);
        insert.Parameters.AddWithValue("tipo", tipo);
        insert.Parameters.AddWithValue("cantidad", movimiento.Cantidad);
        var id = (long)(await insert.ExecuteScalarAsync(ct)
            ?? throw new InvalidOperationException("La base no devolvió el ID del movimiento."));

        var cambio = tipo == "entrada" ? movimiento.Cantidad : -movimiento.Cantidad;
        await transaction.CommitAsync(ct);
        return new(EstadoMovimiento.Registrado,
            new(id, movimiento.ProductoId, tipo, movimiento.Cantidad, existencia.Saldo + cambio));
    }

    public async Task<Existencia?> CambiarMinimoAsync(int productoId, int minimo, CancellationToken ct)
    {
        await using var connection = await _data.OpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        await using var update = new NpgsqlCommand(
            "UPDATE productos SET minimo = @minimo WHERE id = @id", connection, transaction);
        update.Parameters.AddWithValue("id", productoId);
        update.Parameters.AddWithValue("minimo", minimo);
        if (await update.ExecuteNonQueryAsync(ct) == 0)
            return null;

        var items = await LeerExistenciasAsync(connection, transaction, productoId, ct);
        await transaction.CommitAsync(ct);
        return items.Single();
    }

    public async Task<string> ConsultarVersionAsync(CancellationToken ct)
    {
        await using var command = _data.CreateCommand("SHOW server_version");
        return (string?)await command.ExecuteScalarAsync(ct)
            ?? throw new InvalidOperationException("La base no devolvió su versión.");
    }

    private static async Task<List<Existencia>> LeerExistenciasAsync(
        NpgsqlConnection connection, NpgsqlTransaction? transaction, int? productoId, CancellationToken ct)
    {
        const string sql = """
            SELECT p.id, p.nombre, p.minimo,
                   COALESCE(SUM(CASE m.tipo
                       WHEN 'entrada' THEN m.cantidad
                       WHEN 'salida' THEN -m.cantidad
                       ELSE 0
                   END), 0) AS saldo
            FROM productos AS p
            LEFT JOIN movimientos AS m ON m.producto_id = p.id
            WHERE @id IS NULL OR p.id = @id
            GROUP BY p.id, p.nombre, p.minimo
            ORDER BY p.id
            """;
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.Add("id", NpgsqlDbType.Integer).Value = (object?)productoId ?? DBNull.Value;

        await using var reader = await command.ExecuteReaderAsync(ct);
        var items = new List<Existencia>();
        while (await reader.ReadAsync(ct))
            items.Add(new(reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2), reader.GetInt64(3)));

        return items;
    }

    public ValueTask DisposeAsync() => _data.DisposeAsync();
}

