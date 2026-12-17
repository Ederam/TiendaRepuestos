namespace TiendaRepuestos.Domain.Models;

using System;
using TiendaRepuestos.Domain.Enums;

/// <summary>
/// Registro normalizado listo para persistencia masiva mediante COPY binario en PostgreSQL.
/// </summary>
public record ProductoCargaMasivaRegistro(
    Guid Id,
    string Nombre,
    string CodigoParte,
    string Descripcion,
    decimal PrecioVenta,
    decimal Costo,
    int StockActual,
    int StockMinimo,
    EstadoProducto Estado,
    string Origen,
    string Ubicacion,
    string MarcaRepuesto,
    string MarcaVehiculo,
    string Condicion,
    Guid CategoriaId,
    bool EsPrecioFallback
);

/// <summary>
/// Contadores exactos devueltos por la operación atómica de Upsert masivo en base de datos.
/// </summary>
public record ResultadoCargaMasivaLote(
    int Insertados,
    int Actualizados,
    int SinCambios
);

