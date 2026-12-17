namespace TiendaRepuestos.Domain.Ports;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TiendaRepuestos.Domain.Entities;
using TiendaRepuestos.Domain.Models;

/// <summary>
/// Puerto secundario que define las operaciones de persistencia y consulta para la entidad <see cref="Producto"/>.
/// </summary>
public interface IProductoRepository
{
    /// <summary>
    /// Obtiene un repuesto por su identificador único (GUID).
    /// </summary>
    /// <param name="id">Identificador único del repuesto.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>La entidad encontrada o null si no existe.</returns>
    Task<Producto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un repuesto por su código de parte técnico.
    /// </summary>
    /// <param name="codigoParte">Código técnico asignado por fabricante.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>La entidad encontrada o null si no existe.</returns>
    Task<Producto?> GetByCodigoParteAsync(string codigoParte, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la totalidad de los repuestos registrados en el inventario.
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>Colección completa de repuestos.</returns>
    Task<IEnumerable<Producto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca productos mediante coincidencia en nombre o código de parte, con filtro opcional por origen.
    /// </summary>
    /// <param name="searchTerm">Criterio textual de búsqueda.</param>
    /// <param name="origen">Filtro opcional de origen de inventario.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>Colección de productos encontrados.</returns>
    Task<IEnumerable<Producto>> SearchAsync(
        string searchTerm,
        string? origen = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una lista paginada y filtrada de productos junto con el conteo total de coincidencias.
    /// </summary>
    /// <param name="busqueda">Texto de búsqueda sobre nombre o código de parte.</param>
    /// <param name="categoriaId">Identificador opcional de la categoría.</param>
    /// <param name="soloActivos">Indica si solo deben incluirse productos activos.</param>
    /// <param name="pageNumber">Número de página a consultar.</param>
    /// <param name="pageSize">Cantidad de registros por página.</param>
    /// <param name="origen">Filtro opcional por origen de inventario.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>Tupla con los productos de la página y el total absoluto de registros encontrados.</returns>
    Task<(IReadOnlyCollection<Producto> Items, int TotalCount)> ObtenerPaginadoAsync(
        string? busqueda,
        Guid? categoriaId,
        bool? soloActivos,
        int pageNumber,
        int pageSize,
        string? origen = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra un nuevo repuesto en el almacén de datos.
    /// </summary>
    /// <param name="producto">Entidad a persistir.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    Task AddAsync(Producto producto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza los datos de un repuesto existente.
    /// </summary>
    /// <param name="producto">Entidad modificada.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    Task UpdateAsync(Producto producto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una lista de productos existentes que coincidan con una lista de códigos de parte y orígenes.
    /// </summary>
    /// <param name="codigosParte">Colección de códigos a buscar.</param>
    /// <param name="origenes">Colección de orígenes a evaluar.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>Colección de entidades existentes encontradas.</returns>
    Task<IReadOnlyCollection<Producto>> ObtenerPorCodigosYOrigenesAsync(
        IReadOnlyCollection<string> codigosParte,
        IReadOnlyCollection<string> origenes,
        CancellationToken cancellationToken = default);


    /// <summary>
    /// Persiste en lote una colección de nuevos productos y actualiza las entidades modificadas.
    /// </summary>
    /// <param name="nuevosProductos">Colección de entidades nuevas para inserción.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    Task GuardarCambiosLoteAsync(
        IReadOnlyCollection<Producto> nuevosProductos,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta un Upsert masivo de alto rendimiento usando COPY binario nativo de PostgreSQL hacia tabla temporal
    /// seguido de un único INSERT ... ON CONFLICT dentro de una transacción atómica.
    /// </summary>
    /// <param name="registros">Colección deduplicada y normalizada de repuestos a sincronizar.</param>
    /// <param name="cancellationToken">Token de cancelación cooperativa.</param>
    /// <returns>Resumen cuantitativo de registros insertados, actualizados y sin cambios.</returns>
    Task<ResultadoCargaMasivaLote> EjecutarUpsertMasivoAsync(
        IReadOnlyCollection<ProductoCargaMasivaRegistro> registros,
        CancellationToken cancellationToken = default);
}