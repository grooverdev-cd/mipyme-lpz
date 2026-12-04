using System.Data.Common;
using MiPymes.Application;
using MiPymes.Domain;
using MiPymes.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var database = builder.Configuration.GetSection("Database");

builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IInventarioStore>(_ => new PostgresInventarioStore(
    database["Host"] ?? "localhost",
    database["Name"] ?? "mipymes",
    database["User"] ?? "mipymes_dev",
    database["Password"] ?? throw new InvalidOperationException("Configura Database__Password.")));
builder.Services.AddScoped<InventarioService>();

var app = builder.Build();
app.UseExceptionHandler();

app.MapGet("/", () => Results.Ok(new
{
    producto = "Inventario y reposición",
    curso = "SIS-0321",
    rutas = new[] {
        "GET /salud", "GET /productos", "GET /productos/{id}/existencia",
        "POST /movimientos", "PATCH /productos/{id}/minimo", "GET /alertas-reposicion"
    }
}));

app.MapGet("/salud", async (InventarioService servicio, CancellationToken ct) =>
{
    try
    {
        var version = await servicio.ConsultarVersionAsync(ct);
        return Results.Ok(new { estado = "operativo", postgres = version });
    }
    catch (DbException)
    {
        return Results.Problem(title: "La base de datos no está disponible.", statusCode: 503);
    }
});

app.MapGet("/productos", (InventarioService servicio, CancellationToken ct) =>
    servicio.ListarAsync(ct));

app.MapGet("/productos/{id:int}/existencia",
    async (int id, InventarioService servicio, CancellationToken ct) =>
{
    var producto = await servicio.ConsultarAsync(id, ct);
    return producto is null ? ProductoInexistente() : Results.Ok(producto);
});

app.MapPost("/movimientos",
    async (SolicitudMovimiento solicitud, InventarioService servicio, CancellationToken ct) =>
{
    var tipo = solicitud.Tipo?.Trim().ToLowerInvariant() switch
    {
        "entrada" => TipoMovimiento.Entrada,
        "salida" => TipoMovimiento.Salida,
        _ => (TipoMovimiento?)null
    };
    if (solicitud.ProductoId <= 0 || solicitud.Cantidad <= 0 || tipo is null)
        return Results.Problem(title: "ProductoId y cantidad deben ser positivos, y tipo debe ser entrada o salida.",
            statusCode: 400);

    var resultado = await servicio.RegistrarAsync(
        new(solicitud.ProductoId, tipo.Value, solicitud.Cantidad), ct);
    return resultado.Estado switch
    {
        EstadoMovimiento.Registrado => Results.Ok(resultado.Registro),
        EstadoMovimiento.ProductoInexistente => ProductoInexistente(),
        EstadoMovimiento.SaldoInsuficiente => Results.Problem(
            title: "La salida supera la existencia disponible.", statusCode: 409),
        _ => throw new InvalidOperationException("Resultado de movimiento desconocido.")
    };
});

app.MapPatch("/productos/{id:int}/minimo",
    async (int id, SolicitudMinimo solicitud, InventarioService servicio, CancellationToken ct) =>
{
    if (solicitud.Minimo is not int minimo || minimo < 0)
        return Results.Problem(title: "Indica un mínimo entero no negativo.", statusCode: 400);

    var producto = await servicio.CambiarMinimoAsync(id, minimo, ct);
    return producto is null ? ProductoInexistente() : Results.Ok(producto);
});

app.MapGet("/alertas-reposicion", async (InventarioService servicio, CancellationToken ct) =>
{
    var productos = await servicio.ConsultarAlertasAsync(ct);
    return Results.Ok(new { total = productos.Count, productos });
});

app.Run();

static IResult ProductoInexistente() =>
    Results.Problem(title: "El producto no existe.", statusCode: 404);

public sealed record SolicitudMovimiento(int ProductoId, string? Tipo, int Cantidad);
public sealed record SolicitudMinimo(int? Minimo);

