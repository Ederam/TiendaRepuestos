namespace TiendaRepuestos.Application.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TiendaRepuestos.Application.Common;
using TiendaRepuestos.Application.DTOs;
using TiendaRepuestos.Domain.Constants;
using TiendaRepuestos.Domain.Entities;
using TiendaRepuestos.Domain.Enums;
using TiendaRepuestos.Domain.Models;
using TiendaRepuestos.Domain.Ports;

/// <summary>
/// Servicio de aplicación que orquesta los casos de uso del catálogo de repuestos e inventario.
/// </summary>
public class ProductoService
{
    private readonly IProductoRepository _repository;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ProductoService"/> inyectando el repositorio de dominio.
    /// </summary>
    /// <param name="repository">Instancia del puerto de persistencia de productos.</param>
    /// <exception cref="ArgumentNullException">Se lanza si el repositorio es nulo.</exception>
    public ProductoService(IProductoRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    /// <summary>
    /// Registra un nuevo repuesto en el inventario.
    /// </summary>
    /// <param name="dto">Datos para la creación del repuesto.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>El repuesto registrado proyectado en DTO.</returns>
    public async Task<ProductoResponseDto> CrearAsync(CrearProductoDto dto, CancellationToken cancellationToken = default)
    {
        Guid categoriaValidaId = dto.CategoriaId == Guid.Empty ? Guid.NewGuid() : dto.CategoriaId;

        Producto nuevoProducto = new Producto(
            dto.Nombre,
            dto.CodigoParte ?? string.Empty,
            dto.PrecioVenta,
            dto.StockInicial,
            dto.StockMinimo,
            dto.Estado,
            categoriaValidaId
        );

        await _repository.AddAsync(nuevoProducto, cancellationToken);
        return ProductoResponseDto.FromEntity(nuevoProducto);
    }

    /// <summary>
    /// Busca productos mediante coincidencia en nombre o código de parte, con filtro opcional por origen.
    /// </summary>
    /// <param name="query">Criterio de búsqueda.</param>
    /// <param name="origen">Filtro opcional por origen de inventario.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>Colección de repuestos coincidentes.</returns>
    public async Task<IEnumerable<ProductoResponseDto>> BuscarAsync(
        string? query,
        string? origen = null,
        CancellationToken cancellationToken = default)
    {
        string terminoBusqueda = query ?? string.Empty;
        IEnumerable<Producto> productosObtenidos = await _repository.SearchAsync(terminoBusqueda, origen, cancellationToken);
        return productosObtenidos.Select(ProductoResponseDto.FromEntity);
    }

    /// <summary>
    /// Obtiene un producto por su identificador único.
    /// </summary>
    /// <param name="id">Identificador único del repuesto.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>El repuesto si existe; de lo contrario, null.</returns>
    public async Task<ProductoResponseDto?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Producto? producto = await _repository.GetByIdAsync(id, cancellationToken);
        return producto is null ? null : ProductoResponseDto.FromEntity(producto);
    }

    /// <summary>
    /// Actualiza la información descriptiva y precio de un repuesto existente.
    /// </summary>
    /// <param name="id">Identificador único del producto.</param>
    /// <param name="dto">Datos actualizados.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>El repuesto con la información actualizada.</returns>
    /// <exception cref="KeyNotFoundException">Se lanza si el repuesto no existe.</exception>
    public async Task<ProductoResponseDto> ActualizarAsync(Guid id, ActualizarProductoDto dto, CancellationToken cancellationToken = default)
    {
        Producto producto = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException($"No se encontró el repuesto con ID: {id}");

        producto.ActualizarInformacion(dto.Nombre, dto.CodigoParte, dto.CategoriaId, dto.Costo, dto.StockMinimo, dto.StockActual);
        producto.ActualizarPrecio(dto.PrecioVenta);

        if (dto.CategoriaId != Guid.Empty)
        {
            producto.ActualizarCategoria(dto.CategoriaId);
        }

        if (dto.StockMinimo >= 0)
        {
            producto.ActualizarStockMinimo(dto.StockMinimo);
        }

        producto.AsignarMetadatosCatalogo(
            dto.Origen,
            dto.Ubicacion,
            dto.MarcaRepuesto,
            dto.MarcaVehiculo,
            dto.Condicion,
            dto.Costo,
            dto.Descripcion
        );

        producto.ActualizarUbicacionYDescripcion(dto.Ubicacion, dto.Descripcion);
        producto.EstablecerStock(dto.StockActual);

        await _repository.UpdateAsync(producto, cancellationToken);
        return ProductoResponseDto.FromEntity(producto);
    }

    /// <summary>
    /// Ajusta las existencias físicas de un repuesto.
    /// </summary>
    /// <param name="id">Identificador único del repuesto.</param>
    /// <param name="cantidad">Cantidad a sumar o restar del stock.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>El repuesto con el saldo de inventario actualizado.</returns>
    /// <exception cref="KeyNotFoundException">Se lanza si el repuesto no existe.</exception>
    public async Task<ProductoResponseDto> AjustarStockAsync(Guid id, int cantidad, CancellationToken cancellationToken = default)
    {
        Producto producto = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException($"No se encontró el repuesto con ID: {id}");

        producto.AjustarStock(cantidad);

        await _repository.UpdateAsync(producto, cancellationToken);
        return ProductoResponseDto.FromEntity(producto);
    }

    /// <summary>
    /// Consulta el catálogo de repuestos aplicando paginación y criterios de filtrado.
    /// </summary>
    /// <param name="parameters">Parámetros de paginación y filtros.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>Resultado paginado con la colección de repuestos y metadatos de navegación.</returns>
    public async Task<PagedResult<ProductoResponseDto>> ObtenerPaginadoAsync(
        ConsultaProductosParameters parameters,
        CancellationToken cancellationToken = default)
    {
        (IReadOnlyCollection<Producto> items, int totalCount) = await _repository.ObtenerPaginadoAsync(
            parameters.Busqueda,
            parameters.CategoriaId,
            parameters.SoloActivos,
            parameters.PageNumber,
            parameters.PageSize,
            parameters.Origen,
            cancellationToken);

        List<ProductoResponseDto> dtos = items.Select(ProductoResponseDto.FromEntity).ToList();

        return new PagedResult<ProductoResponseDto>(dtos, totalCount, parameters.PageNumber, parameters.PageSize);
    }

    /// <summary>
    /// Procesa una carga masiva de repuestos realizando un Upsert masivo atómico mediante COPY binario
    /// de PostgreSQL sobre la clave compuesta (CodigoParte, Origen), protegiendo precios reales (&gt; 0)
    /// frente a valores en cero o fallbacks temporales controlados.
    /// </summary>
    /// <param name="items">Colección de registros entrantes desde archivo.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>Resumen del procesamiento con cantidades de creados, actualizados, sin cambios y omitidos.</returns>
    public async Task<CargaMasivaResultadoDto> CargaMasivaAsync(
        IReadOnlyCollection<CargaMasivaItemDto> items,
        CancellationToken cancellationToken = default)
    {
        if (items == null || items.Count == 0)
        {
            return new CargaMasivaResultadoDto(0, 0, 0, 0, 0, new List<string> { "No se proporcionaron registros para procesar." });
        }

        int omitidos = 0;
        int duplicadosConsolidados = 0;
        Dictionary<string, ProductoCargaMasivaRegistro> registrosPorClave = new Dictionary<string, ProductoCargaMasivaRegistro>(StringComparer.OrdinalIgnoreCase);

        foreach (CargaMasivaItemDto item in items)
        {
            if (string.IsNullOrWhiteSpace(item.CodigoParte) || string.IsNullOrWhiteSpace(item.Nombre))
            {
                omitidos++;
                continue;
            }

            ProductoCargaMasivaRegistro registro = ConstruirRegistroCargaMasiva(item);
            string clave = GenerarClaveCompuesta(registro.Origen, registro.CodigoParte);

            if (registrosPorClave.TryGetValue(clave, out ProductoCargaMasivaRegistro? previo))
            {
                registrosPorClave[clave] = CombinarDuplicadoEnLote(previo, registro);
                duplicadosConsolidados++;
            }
            else
            {
                registrosPorClave.Add(clave, registro);
            }
        }

        if (registrosPorClave.Count == 0)
        {
            return new CargaMasivaResultadoDto(
                TotalProcesados: items.Count,
                Insertados: 0,
                Actualizados: 0,
                SinCambios: 0,
                Omitidos: omitidos,
                Mensajes: new List<string> { $"No se encontraron registros válidos para importar. Omitidos: {omitidos}." }
            );
        }

        List<ProductoCargaMasivaRegistro> loteNormalizado = registrosPorClave.Values.ToList();
        ResultadoCargaMasivaLote resultadoLote = await _repository.EjecutarUpsertMasivoAsync(loteNormalizado, cancellationToken);

        List<string> mensajes = new List<string>
        {
            $"Carga masiva completada mediante COPY binario: {resultadoLote.Insertados} creados, {resultadoLote.Actualizados} actualizados, {resultadoLote.SinCambios} sin cambios, {omitidos} omitidos."
        };

        if (duplicadosConsolidados > 0)
        {
            mensajes.Add($"Se consolidaron {duplicadosConsolidados} filas repetidas por (Código + Origen) dentro del mismo lote.");
        }

        return new CargaMasivaResultadoDto(
            TotalProcesados: items.Count,
            Insertados: resultadoLote.Insertados,
            Actualizados: resultadoLote.Actualizados,
            SinCambios: resultadoLote.SinCambios,
            Omitidos: omitidos,
            Mensajes: mensajes
        );
    }

    /// <summary>
    /// Genera la clave compuesta para el índice en memoria en tiempo O(1).
    /// </summary>
    private static string GenerarClaveCompuesta(string? origen, string codigoParte)
    {
        string origenNormalizado = OrigenesInventario.Normalizar(origen);
        string codigoNormalizado = codigoParte.Trim().ToUpperInvariant();
        return $"{origenNormalizado}::{codigoNormalizado}";
    }

    /// <summary>
    /// Normaliza y sanea un elemento de carga masiva respetando restricciones de longitud y dominio.
    /// </summary>
    private static ProductoCargaMasivaRegistro ConstruirRegistroCargaMasiva(CargaMasivaItemDto dto)
    {
        string origenNormalizado = Truncar(OrigenesInventario.Normalizar(dto.Origen), 50);
        string codigoNormalizado = Truncar(dto.CodigoParte.Trim().ToUpperInvariant(), 50);
        string nombreNormalizado = Truncar(dto.Nombre.Trim(), 150);
        string descripcionNormalizada = dto.Descripcion?.Trim() ?? string.Empty;
        string ubicacionNormalizada = string.IsNullOrWhiteSpace(dto.Ubicacion)
            ? string.Empty
            : Truncar(dto.Ubicacion.Trim().ToUpperInvariant(), 100);
        string marcaRepuestoNormalizada = string.IsNullOrWhiteSpace(dto.MarcaRepuesto)
            ? string.Empty
            : Truncar(dto.MarcaRepuesto.Trim(), 100);
        string marcaVehiculoNormalizada = string.IsNullOrWhiteSpace(dto.MarcaVehiculo)
            ? string.Empty
            : Truncar(dto.MarcaVehiculo.Trim(), 100);
        string condicionNormalizada = string.IsNullOrWhiteSpace(dto.Condicion)
            ? string.Empty
            : Truncar(dto.Condicion.Trim(), 50);

        decimal precioNormalizado = dto.PrecioVenta < 0m ? 0m : dto.PrecioVenta;
        decimal costoNormalizado = dto.Costo < 0m ? 0m : dto.Costo;
        int stockNormalizado = dto.StockActual < 0 ? 0 : dto.StockActual;
        EstadoProducto estado = InferirEstadoProducto(condicionNormalizada);

        return new ProductoCargaMasivaRegistro(
            Id: Guid.NewGuid(),
            Nombre: nombreNormalizado,
            CodigoParte: codigoNormalizado,
            Descripcion: descripcionNormalizada,
            PrecioVenta: precioNormalizado,
            Costo: costoNormalizado,
            StockActual: stockNormalizado,
            StockMinimo: 2,
            Estado: estado,
            Origen: origenNormalizado,
            Ubicacion: ubicacionNormalizada,
            MarcaRepuesto: marcaRepuestoNormalizada,
            MarcaVehiculo: marcaVehiculoNormalizada,
            Condicion: condicionNormalizada,
            CategoriaId: dto.CategoriaId ?? Guid.Empty,
            EsPrecioFallback: dto.EsPrecioFallback
        );
    }

    /// <summary>
    /// Consolida dos filas con la misma clave (CodigoParte, Origen) dentro de un mismo lote,
    /// evitando sobrescribir precios reales (&gt; 0) por valores en cero o fallbacks temporales.
    /// </summary>
    private static ProductoCargaMasivaRegistro CombinarDuplicadoEnLote(
        ProductoCargaMasivaRegistro previo,
        ProductoCargaMasivaRegistro entrante)
    {
        bool conservarPrecioPrevio = previo.PrecioVenta > 0m && !previo.EsPrecioFallback && (entrante.PrecioVenta <= 0m || entrante.EsPrecioFallback);
        decimal precioFinal = conservarPrecioPrevio
            ? previo.PrecioVenta
            : (entrante.PrecioVenta > 0m ? entrante.PrecioVenta : previo.PrecioVenta);

        bool esFallbackFinal = conservarPrecioPrevio
            ? false
            : (entrante.PrecioVenta > 0m ? entrante.EsPrecioFallback : previo.EsPrecioFallback);

        bool conservarCostoPrevio = previo.Costo > 0m && !previo.EsPrecioFallback && (entrante.Costo <= 0m || entrante.EsPrecioFallback);
        decimal costoFinal = conservarCostoPrevio
            ? previo.Costo
            : (entrante.Costo > 0m ? entrante.Costo : previo.Costo);

        return entrante with
        {
            Id = previo.Id,
            PrecioVenta = precioFinal,
            Costo = costoFinal,
            EsPrecioFallback = esFallbackFinal,
            Descripcion = string.IsNullOrWhiteSpace(entrante.Descripcion) ? previo.Descripcion : entrante.Descripcion,
            Ubicacion = string.IsNullOrWhiteSpace(entrante.Ubicacion) ? previo.Ubicacion : entrante.Ubicacion,
            MarcaRepuesto = string.IsNullOrWhiteSpace(entrante.MarcaRepuesto) ? previo.MarcaRepuesto : entrante.MarcaRepuesto,
            MarcaVehiculo = string.IsNullOrWhiteSpace(entrante.MarcaVehiculo) ? previo.MarcaVehiculo : entrante.MarcaVehiculo,
            Condicion = string.IsNullOrWhiteSpace(entrante.Condicion) ? previo.Condicion : entrante.Condicion,
            CategoriaId = entrante.CategoriaId != Guid.Empty ? entrante.CategoriaId : previo.CategoriaId
        };
    }

    private static EstadoProducto InferirEstadoProducto(string condicion)
    {
        if (string.IsNullOrWhiteSpace(condicion))
        {
            return EstadoProducto.Nuevo;
        }

        if (condicion.StartsWith("SEG", StringComparison.OrdinalIgnoreCase)
            || condicion.Contains("USAD", StringComparison.OrdinalIgnoreCase))
        {
            return EstadoProducto.SegundaMano;
        }

        return EstadoProducto.Nuevo;
    }

    private static string Truncar(string valor, int longitudMaxima)
    {
        return valor.Length <= longitudMaxima ? valor : valor.Substring(0, longitudMaxima);
    }
}