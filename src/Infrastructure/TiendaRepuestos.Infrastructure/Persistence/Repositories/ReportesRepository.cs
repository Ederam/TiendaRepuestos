namespace TiendaRepuestos.Infrastructure.Persistence.Repositories;

using Dapper;
using Microsoft.Extensions.Configuration;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TiendaRepuestos.Application.DTOs.Reportes;
using TiendaRepuestos.Application.Ports;
using TiendaRepuestos.Domain.Constants;
using TiendaRepuestos.Domain.Enums;

/// <summary>
/// Adaptador de infraestructura para reportes analíticos utilizando Dapper y consultas directas sobre PostgreSQL.
/// </summary>
public class ReportesRepository : IReportesRepository
{
    private readonly string _connectionString;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ReportesRepository"/>.
    /// </summary>
    /// <param name="configuration">Instancia para obtener la cadena de conexión configurada.</param>
    public ReportesRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Cadena de conexión 'DefaultConnection' no encontrada.");
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ReporteStockCriticoDto>> ObtenerProductosStockCriticoAsync(CancellationToken cancellationToken = default)
    {
        // Se utilizan comillas dobles para respetar la convención PascalCase generada por EF Core en PostgreSQL
        const string sql = @"
            SELECT 
                p.""Id"" AS Id,
                p.""Nombre"" AS Nombre,
                p.""CodigoParte"" AS CodigoParte,
                COALESCE(c.""Nombre"", 'Sin Categoría') AS Categoria,
                p.""StockActual"" AS StockActual,
                p.""StockMinimo"" AS StockMinimo
            FROM ""productos"" p
            LEFT JOIN ""Categorias"" c ON p.""CategoriaId"" = c.""Id""
            WHERE p.""StockActual"" <= p.""StockMinimo""
              AND p.""Activo"" = TRUE
            ORDER BY (p.""StockActual"" - p.""StockMinimo"") ASC;";

        await using NpgsqlConnection connection = new NpgsqlConnection(_connectionString);
        CommandDefinition command = new CommandDefinition(sql, cancellationToken: cancellationToken);

        return await connection.QueryAsync<ReporteStockCriticoDto>(command);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ReporteTopProductoDto>> ObtenerTopProductosMasVendidosAsync(int limite = 5, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT 
                dv.""ProductoId"" AS ProductoId,
                dv.""NombreProducto"" AS NombreProducto,
                SUM(dv.""Cantidad"")::int AS TotalUnidadesVendidas,
                SUM(dv.""Subtotal"")::numeric(18,2) AS TotalRecaudado
            FROM ""DetallesVenta"" dv
            INNER JOIN ""Ventas"" v ON dv.""VentaId"" = v.""Id""
            WHERE v.""Estado"" = @EstadoCompletada
            GROUP BY dv.""ProductoId"", dv.""NombreProducto""
            ORDER BY TotalUnidadesVendidas DESC
            LIMIT @Limite;";

        await using NpgsqlConnection connection = new NpgsqlConnection(_connectionString);
        CommandDefinition command = new CommandDefinition(
            sql,
            new { Limite = limite, EstadoCompletada = (int)EstadoVenta.Completada },
            cancellationToken: cancellationToken);

        return await connection.QueryAsync<ReporteTopProductoDto>(command);
    }

    /// <inheritdoc />
    public async Task<ReporteDashboardDto> ObtenerDashboardMetricasAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
            -- 1. Ingresos y transacciones completadas hoy (hora local Colombia)
            SELECT
                COALESCE(SUM(v.""Total""), 0)::numeric(18,2) AS IngresosHoy,
                COUNT(*)::int AS TransaccionesHoy
            FROM ""Ventas"" v
            WHERE v.""Estado"" = @EstadoCompletada
              AND (v.""FechaVenta"" AT TIME ZONE 'America/Bogota')::date = (CURRENT_TIMESTAMP AT TIME ZONE 'America/Bogota')::date;

            -- 2. Estado actual del catálogo activo y repuestos bajo mínimo
            SELECT
                COUNT(*) FILTER (WHERE p.""StockActual"" <= p.""StockMinimo"")::int AS RepuestosBajoMinimo,
                COUNT(*)::int AS CatalogoActivo
            FROM ""productos"" p
            WHERE p.""Activo"" = TRUE;

            -- 3. Top 5 repuestos más vendidos en ventas completadas
            SELECT
                dv.""ProductoId"" AS ProductoId,
                COALESCE(p.""CodigoParte"", 'SIN-COD') AS CodigoParte,
                dv.""NombreProducto"" AS NombreProducto,
                COALESCE(p.""Origen"", @OrigenPropioDefault) AS Origen,
                COALESCE(c.""Nombre"", 'Sin Categoría') AS Categoria,
                SUM(dv.""Cantidad"")::int AS UnidadesVendidas,
                SUM(dv.""Subtotal"")::numeric(18,2) AS IngresosGenerados
            FROM ""DetallesVenta"" dv
            INNER JOIN ""Ventas"" v ON dv.""VentaId"" = v.""Id""
            LEFT JOIN ""productos"" p ON dv.""ProductoId"" = p.""Id""
            LEFT JOIN ""Categorias"" c ON p.""CategoriaId"" = c.""Id""
            WHERE v.""Estado"" = @EstadoCompletada
            GROUP BY dv.""ProductoId"", p.""CodigoParte"", dv.""NombreProducto"", p.""Origen"", c.""Nombre""
            ORDER BY UnidadesVendidas DESC, IngresosGenerados DESC
            LIMIT 5;

            -- 4. Distribución de ventas completadas por medio de pago
            SELECT
                CASE v.""MetodoPago""
                    WHEN 1 THEN 'Efectivo'
                    WHEN 2 THEN 'TarjetaDebito'
                    WHEN 3 THEN 'TarjetaCredito'
                    WHEN 4 THEN 'Transferencia'
                    ELSE 'Otro'
                END AS MetodoPago,
                COALESCE(SUM(v.""Total""), 0)::numeric(18,2) AS Monto,
                COUNT(*)::int AS Transacciones,
                CASE
                    WHEN SUM(SUM(v.""Total"")) OVER () > 0
                        THEN ROUND((SUM(v.""Total"") * 100.0) / SUM(SUM(v.""Total"")) OVER (), 2)::numeric(5,2)
                    ELSE 0::numeric(5,2)
                END AS Porcentaje
            FROM ""Ventas"" v
            WHERE v.""Estado"" = @EstadoCompletada
            GROUP BY v.""MetodoPago""
            ORDER BY Monto DESC;

            -- 5. Margen estimado de hoy diferenciando inventario propio vs terceros (sobre ítems con costo > 0)
            WITH detalles_hoy AS (
                SELECT
                    dv.""Subtotal"" AS subtotal,
                    dv.""Cantidad"" AS cantidad,
                    COALESCE(p.""Costo"", 0) AS costo_unitario,
                    UPPER(COALESCE(p.""Origen"", @OrigenPropioDefault)) LIKE @PatronPropio AS es_propio
                FROM ""DetallesVenta"" dv
                INNER JOIN ""Ventas"" v ON dv.""VentaId"" = v.""Id""
                LEFT JOIN ""productos"" p ON dv.""ProductoId"" = p.""Id""
                WHERE v.""Estado"" = @EstadoCompletada
                  AND (v.""FechaVenta"" AT TIME ZONE 'America/Bogota')::date = (CURRENT_TIMESTAMP AT TIME ZONE 'America/Bogota')::date
            ),
            agregado AS (
                SELECT
                    COALESCE(SUM(subtotal) FILTER (WHERE costo_unitario > 0 AND es_propio), 0)::numeric(18,2) AS ingresos_propios,
                    COALESCE(SUM(costo_unitario * cantidad) FILTER (WHERE costo_unitario > 0 AND es_propio), 0)::numeric(18,2) AS costo_propio,
                    COALESCE(SUM(subtotal) FILTER (WHERE costo_unitario > 0 AND NOT es_propio), 0)::numeric(18,2) AS ingresos_terceros,
                    COALESCE(SUM(costo_unitario * cantidad) FILTER (WHERE costo_unitario > 0 AND NOT es_propio), 0)::numeric(18,2) AS costo_terceros,
                    COUNT(*) FILTER (WHERE costo_unitario > 0)::int AS items_con_costo,
                    COUNT(*) FILTER (WHERE costo_unitario <= 0)::int AS items_sin_costo
                FROM detalles_hoy
            )
            SELECT
                ingresos_propios AS IngresosPropios,
                costo_propio AS CostoPropio,
                (ingresos_propios - costo_propio)::numeric(18,2) AS MargenPropio,
                CASE
                    WHEN ingresos_propios > 0
                        THEN ROUND(((ingresos_propios - costo_propio) * 100.0) / ingresos_propios, 2)::numeric(6,2)
                    ELSE 0::numeric(6,2)
                END AS PorcentajeMargenPropio,
                ingresos_terceros AS IngresosTerceros,
                costo_terceros AS CostoTerceros,
                (ingresos_terceros - costo_terceros)::numeric(18,2) AS MargenTerceros,
                CASE
                    WHEN ingresos_terceros > 0
                        THEN ROUND(((ingresos_terceros - costo_terceros) * 100.0) / ingresos_terceros, 2)::numeric(6,2)
                    ELSE 0::numeric(6,2)
                END AS PorcentajeMargenTerceros,
                items_con_costo AS ItemsConCostoRegistrado,
                items_sin_costo AS ItemsSinCostoRegistrado
            FROM agregado;";

        await using NpgsqlConnection connection = new NpgsqlConnection(_connectionString);
        CommandDefinition command = new CommandDefinition(
            sql,
            new
            {
                EstadoCompletada = (int)EstadoVenta.Completada,
                OrigenPropioDefault = OrigenesInventario.PropioMacrolatas,
                PatronPropio = $"{OrigenesInventario.PrefijoPropio}%"
            },
            cancellationToken: cancellationToken);

        await using SqlMapper.GridReader multi = await connection.QueryMultipleAsync(command);

        VentasHoyRow ventasHoy = await multi.ReadSingleAsync<VentasHoyRow>();
        CatalogoResumenRow catalogo = await multi.ReadSingleAsync<CatalogoResumenRow>();
        List<ReporteDashboardTopRepuestoDto> topRepuestos = (await multi.ReadAsync<ReporteDashboardTopRepuestoDto>()).ToList();
        List<ReporteDistribucionMedioPagoDto> distribucionPagos = (await multi.ReadAsync<ReporteDistribucionMedioPagoDto>()).ToList();
        MargenHoyRow margenRow = await multi.ReadSingleAsync<MargenHoyRow>();

        ReporteMargenSegmentoDto ventaPropia = new ReporteMargenSegmentoDto
        {
            Ingresos = margenRow.IngresosPropios,
            CostoEstimado = margenRow.CostoPropio,
            MargenEstimado = margenRow.MargenPropio,
            PorcentajeMargen = margenRow.PorcentajeMargenPropio
        };

        ReporteMargenSegmentoDto ventaTerceros = new ReporteMargenSegmentoDto
        {
            Ingresos = margenRow.IngresosTerceros,
            CostoEstimado = margenRow.CostoTerceros,
            MargenEstimado = margenRow.MargenTerceros,
            PorcentajeMargen = margenRow.PorcentajeMargenTerceros
        };

        ReporteMargenEstimadoHoyDto margenEstimadoHoy = new ReporteMargenEstimadoHoyDto
        {
            Disponible = margenRow.ItemsConCostoRegistrado > 0,
            MargenTotal = margenRow.MargenPropio + margenRow.MargenTerceros,
            VentaPropia = ventaPropia,
            VentaTerceros = ventaTerceros,
            ItemsConCostoRegistrado = margenRow.ItemsConCostoRegistrado,
            ItemsSinCostoRegistrado = margenRow.ItemsSinCostoRegistrado
        };

        return new ReporteDashboardDto
        {
            IngresosHoy = ventasHoy.IngresosHoy,
            TransaccionesHoy = ventasHoy.TransaccionesHoy,
            RepuestosBajoMinimo = catalogo.RepuestosBajoMinimo,
            CatalogoActivo = catalogo.CatalogoActivo,
            TopRepuestosVendidos = topRepuestos,
            DistribucionPorMedioPago = distribucionPagos,
            MargenEstimadoHoy = margenEstimadoHoy
        };
    }

    private sealed class VentasHoyRow
    {
        public decimal IngresosHoy { get; init; }
        public int TransaccionesHoy { get; init; }
    }

    private sealed class CatalogoResumenRow
    {
        public int RepuestosBajoMinimo { get; init; }
        public int CatalogoActivo { get; init; }
    }

    private sealed class MargenHoyRow
    {
        public decimal IngresosPropios { get; init; }
        public decimal CostoPropio { get; init; }
        public decimal MargenPropio { get; init; }
        public decimal PorcentajeMargenPropio { get; init; }
        public decimal IngresosTerceros { get; init; }
        public decimal CostoTerceros { get; init; }
        public decimal MargenTerceros { get; init; }
        public decimal PorcentajeMargenTerceros { get; init; }
        public int ItemsConCostoRegistrado { get; init; }
        public int ItemsSinCostoRegistrado { get; init; }
    }
}