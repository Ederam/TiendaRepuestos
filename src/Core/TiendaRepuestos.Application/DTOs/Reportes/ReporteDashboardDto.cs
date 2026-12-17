namespace TiendaRepuestos.Application.DTOs.Reportes;

using System;
using System.Collections.Generic;

/// <summary>
/// Respuesta consolidada de métricas operativas y financieras para el dashboard ejecutivo.
/// </summary>
public record ReporteDashboardDto
{
    /// <summary>
    /// Total monetario facturado hoy (ventas completadas en hora local de Colombia).
    /// </summary>
    public decimal IngresosHoy { get; init; }

    /// <summary>
    /// Cantidad total de ventas completadas registradas hoy.
    /// </summary>
    public int TransaccionesHoy { get; init; }

    /// <summary>
    /// Número de repuestos activos con existencias iguales o inferiores a su stock mínimo.
    /// </summary>
    public int RepuestosBajoMinimo { get; init; }

    /// <summary>
    /// Total de referencias activas registradas en el catálogo.
    /// </summary>
    public int CatalogoActivo { get; init; }

    /// <summary>
    /// Ranking Top 5 de los repuestos con mayor volumen de unidades vendidas.
    /// </summary>
    public IReadOnlyList<ReporteDashboardTopRepuestoDto> TopRepuestosVendidos { get; init; } = Array.Empty<ReporteDashboardTopRepuestoDto>();

    /// <summary>
    /// Distribución de ingresos y transacciones por medio de pago.
    /// </summary>
    public IReadOnlyList<ReporteDistribucionMedioPagoDto> DistribucionPorMedioPago { get; init; } = Array.Empty<ReporteDistribucionMedioPagoDto>();

    /// <summary>
    /// Estimación del margen bruto de las ventas del día diferenciando inventario propio frente a terceros.
    /// </summary>
    public ReporteMargenEstimadoHoyDto MargenEstimadoHoy { get; init; } = new ReporteMargenEstimadoHoyDto();
}

/// <summary>
/// Detalle de un repuesto dentro del Top 5 de ventas del dashboard.
/// </summary>
public record ReporteDashboardTopRepuestoDto
{
    /// <summary>
    /// Identificador único del producto.
    /// </summary>
    public Guid ProductoId { get; init; }

    /// <summary>
    /// Código de parte o SKU del repuesto.
    /// </summary>
    public string CodigoParte { get; init; } = string.Empty;

    /// <summary>
    /// Nombre comercial del repuesto.
    /// </summary>
    public string NombreProducto { get; init; } = string.Empty;

    /// <summary>
    /// Origen del inventario (ej. PROPIO_MACROLATAS, EXTERNO_EUROCAR).
    /// </summary>
    public string Origen { get; init; } = string.Empty;

    /// <summary>
    /// Categoría asociada al producto.
    /// </summary>
    public string Categoria { get; init; } = string.Empty;

    /// <summary>
    /// Total de unidades comercializadas en ventas completadas.
    /// </summary>
    public int UnidadesVendidas { get; init; }

    /// <summary>
    /// Ingresos acumulados generados por el repuesto.
    /// </summary>
    public decimal IngresosGenerados { get; init; }
}

/// <summary>
/// Distribución financiera consolidada por medio de pago.
/// </summary>
public record ReporteDistribucionMedioPagoDto
{
    /// <summary>
    /// Nombre del medio de pago (Efectivo, TarjetaDebito, TarjetaCredito, Transferencia).
    /// </summary>
    public string MetodoPago { get; init; } = string.Empty;

    /// <summary>
    /// Suma total facturada bajo este medio de pago.
    /// </summary>
    public decimal Monto { get; init; }

    /// <summary>
    /// Número de transacciones completadas con este medio de pago.
    /// </summary>
    public int Transacciones { get; init; }

    /// <summary>
    /// Porcentaje de participación sobre el monto total facturado (0 a 100).
    /// </summary>
    public decimal Porcentaje { get; init; }
}

/// <summary>
/// Estimación del margen diario segmentado entre venta de inventario propio y venta de terceros/aliados.
/// </summary>
public record ReporteMargenEstimadoHoyDto
{
    /// <summary>
    /// Indica si existieron ítems vendidos hoy con costo unitario registrado (&gt; 0) para estimar el margen.
    /// </summary>
    public bool Disponible { get; init; }

    /// <summary>
    /// Margen bruto estimado total de las ventas de hoy con costo registrado.
    /// </summary>
    public decimal MargenTotal { get; init; }

    /// <summary>
    /// Desglose financiero de ventas correspondientes a inventario propio (PROPIO_*).
    /// </summary>
    public ReporteMargenSegmentoDto VentaPropia { get; init; } = new ReporteMargenSegmentoDto();

    /// <summary>
    /// Desglose financiero de ventas correspondientes a inventario de terceros/aliados (ej. EXTERNO_EUROCAR).
    /// </summary>
    public ReporteMargenSegmentoDto VentaTerceros { get; init; } = new ReporteMargenSegmentoDto();

    /// <summary>
    /// Cantidad de renglones vendidos hoy que cuentan con costo registrado (&gt; 0).
    /// </summary>
    public int ItemsConCostoRegistrado { get; init; }

    /// <summary>
    /// Cantidad de renglones vendidos hoy sin costo registrado (= 0), excluidos del cálculo de margen.
    /// </summary>
    public int ItemsSinCostoRegistrado { get; init; }
}

/// <summary>
/// Métricas de ingresos, costo y margen bruto estimado para un segmento de origen de inventario.
/// </summary>
public record ReporteMargenSegmentoDto
{
    /// <summary>
    /// Suma de subtotales vendidos hoy con costo registrado en este segmento.
    /// </summary>
    public decimal Ingresos { get; init; }

    /// <summary>
    /// Costo total estimado (costo unitario * cantidad) en este segmento.
    /// </summary>
    public decimal CostoEstimado { get; init; }

    /// <summary>
    /// Utilidad bruta estimada (Ingresos - CostoEstimado).
    /// </summary>
    public decimal MargenEstimado { get; init; }

    /// <summary>
    /// Porcentaje de margen bruto sobre los ingresos del segmento (0 a 100).
    /// </summary>
    public decimal PorcentajeMargen { get; init; }
}

