namespace TiendaRepuestos.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using TiendaRepuestos.Domain.Common;
using TiendaRepuestos.Domain.Constants;
using TiendaRepuestos.Domain.Entities;
using TiendaRepuestos.Domain.Models;
using TiendaRepuestos.Domain.Ports;

/// <summary>
/// Implementaci�n de infraestructura para la gesti�n de productos mediante Entity Framework Core y PostgreSQL.
/// </summary>
public class ProductoRepository : IProductoRepository
{
    private static readonly MethodInfo StringToLowerMethod =
        typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)
        ?? throw new InvalidOperationException("No se pudo resolver el método string.ToLower().");

    private static readonly MethodInfo StringContainsMethod =
        typeof(string).GetMethod(nameof(string.Contains), new Type[] { typeof(string) })
        ?? throw new InvalidOperationException("No se pudo resolver el método string.Contains(string).");

    private readonly ApplicationDbContext _context;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ProductoRepository"/>.
    /// </summary>
    /// <param name="context">Contexto principal de la base de datos.</param>
    /// <exception cref="ArgumentNullException">Se lanza si el contexto provisto es nulo.</exception>
    public ProductoRepository(ApplicationDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <inheritdoc/>
    public async Task<Producto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Productos
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<Producto?> GetByCodigoParteAsync(string codigoParte, CancellationToken cancellationToken = default)
    {
        string codigoNormalizado = codigoParte.Trim().ToUpper();
        return await _context.Productos
            .FirstOrDefaultAsync(p => p.CodigoParte.ToUpper() == codigoNormalizado, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<Producto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Productos
            .AsNoTracking()
            .OrderBy(p => p.Nombre)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<Producto>> SearchAsync(
        string searchTerm,
        string? origen = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Producto> query = _context.Productos
            .AsNoTracking()
            .Where(p => p.Activo);

        query = AplicarFiltroOrigen(query, origen);

        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return await query
                .OrderBy(p => p.Nombre)
                .Take(20)
                .ToListAsync(cancellationToken);
        }

        string term = searchTerm.Trim().ToUpper();

        return await query
            .Where(p => p.Nombre.ToUpper().Contains(term) || p.CodigoParte.ToUpper().Contains(term))
            .OrderBy(p => p.Nombre)
            .Take(50)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<(IReadOnlyCollection<Producto> Items, int TotalCount)> ObtenerPaginadoAsync(
        string? busqueda,
        Guid? categoriaId,
        bool? soloActivos,
        int pageNumber,
        int pageSize,
        string? origen = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Producto> query = _context.Productos.AsNoTracking();

        if (soloActivos.HasValue)
        {
            query = query.Where(p => p.Activo == soloActivos.Value);
        }

        if (categoriaId.HasValue)
        {
            query = query.Where(p => p.CategoriaId == categoriaId.Value);
        }

        query = AplicarFiltroOrigen(query, origen);

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            string[] tokens = busqueda.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (string token in tokens)
            {
                IReadOnlyList<string> terminosEquivalentes = CollisionTermsNormalizer.GetSynonyms(token);
                if (terminosEquivalentes.Count > 0)
                {
                    Expression<Func<Producto, bool>> predicado = ConstruirPredicadoBusqueda(terminosEquivalentes);
                    query = query.Where(predicado);
                }
            }
        }

        int totalCount = await query.CountAsync(cancellationToken);

        List<Producto> items = await query
            .OrderBy(p => p.Nombre)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items.AsReadOnly(), totalCount);
    }

    /// <inheritdoc/>
    public async Task AddAsync(Producto producto, CancellationToken cancellationToken = default)
    {
        await _context.Productos.AddAsync(producto, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task UpdateAsync(Producto producto, CancellationToken cancellationToken = default)
    {
        EntityEntry<Producto> entry = _context.Entry(producto);
        if (entry.State == EntityState.Detached)
        {
            _context.Productos.Update(producto);
        }
        else
        {
            entry.State = EntityState.Modified;
            entry.Property(p => p.StockActual).IsModified = true;
            entry.Property(p => p.StockMinimo).IsModified = true;
            entry.Property(p => p.Costo).IsModified = true;
            entry.Property(p => p.PrecioVenta).IsModified = true;
            entry.Property(p => p.CategoriaId).IsModified = true;
            entry.Property(p => p.Ubicacion).IsModified = true;
            entry.Property(p => p.Descripcion).IsModified = true;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyCollection<Producto>> ObtenerPorCodigosYOrigenesAsync(
        IReadOnlyCollection<string> codigosParte,
        IReadOnlyCollection<string> origenes,
        CancellationToken cancellationToken = default)
    {
        List<string> codigosNormalizados = codigosParte.Select(c => c.ToUpper().Trim()).Distinct().ToList();
        List<string> origenesNormalizados = origenes.Select(o => o.ToUpper().Trim()).Distinct().ToList();

        List<Producto> coincidentes = await _context.Productos
            .Where(p => origenesNormalizados.Contains(p.Origen.ToUpper()) &&
                        codigosNormalizados.Contains(p.CodigoParte.ToUpper()))
            .ToListAsync(cancellationToken);

        return coincidentes.AsReadOnly();
    }

    /// <inheritdoc/>
    public async Task GuardarCambiosLoteAsync(
        IReadOnlyCollection<Producto> nuevosProductos,
        CancellationToken cancellationToken = default)
    {
        if (nuevosProductos.Count > 0)
        {
            await _context.Productos.AddRangeAsync(nuevosProductos, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<ResultadoCargaMasivaLote> EjecutarUpsertMasivoAsync(
        IReadOnlyCollection<ProductoCargaMasivaRegistro> registros,
        CancellationToken cancellationToken = default)
    {
        if (registros == null || registros.Count == 0)
        {
            return new ResultadoCargaMasivaLote(0, 0, 0);
        }

        string connectionString = _context.Database.GetConnectionString()
            ?? throw new InvalidOperationException("No se encontró la cadena de conexión de PostgreSQL para ejecutar el COPY binario.");

        const string createTempTableSql = @"
            CREATE TEMP TABLE tmp_productos_carga (
                ""Id"" uuid NOT NULL,
                ""Nombre"" character varying(150) NOT NULL,
                ""CodigoParte"" character varying(50) NOT NULL,
                ""Descripcion"" text NOT NULL,
                ""PrecioVenta"" numeric(18,2) NOT NULL,
                ""Costo"" numeric(18,2) NOT NULL,
                ""StockActual"" integer NOT NULL,
                ""StockMinimo"" integer NOT NULL,
                ""Estado"" integer NOT NULL,
                ""Origen"" character varying(50) NOT NULL,
                ""Ubicacion"" character varying(100) NOT NULL,
                ""MarcaRepuesto"" character varying(100) NOT NULL,
                ""MarcaVehiculo"" character varying(100) NOT NULL,
                ""Condicion"" character varying(50) NOT NULL,
                ""CategoriaId"" uuid NOT NULL,
                ""EsPrecioFallback"" boolean NOT NULL
            ) ON COMMIT DROP;";

        const string copyBinarySql = @"
            COPY tmp_productos_carga (
                ""Id"",
                ""Nombre"",
                ""CodigoParte"",
                ""Descripcion"",
                ""PrecioVenta"",
                ""Costo"",
                ""StockActual"",
                ""StockMinimo"",
                ""Estado"",
                ""Origen"",
                ""Ubicacion"",
                ""MarcaRepuesto"",
                ""MarcaVehiculo"",
                ""Condicion"",
                ""CategoriaId"",
                ""EsPrecioFallback""
            ) FROM STDIN (FORMAT BINARY);";

        const string upsertSql = @"
            INSERT INTO productos (
                ""Id"",
                ""Nombre"",
                ""CodigoParte"",
                ""Descripcion"",
                ""PrecioVenta"",
                ""Costo"",
                ""StockActual"",
                ""StockMinimo"",
                ""Estado"",
                ""Origen"",
                ""Ubicacion"",
                ""MarcaRepuesto"",
                ""MarcaVehiculo"",
                ""Condicion"",
                ""CategoriaId"",
                ""Activo""
            )
            SELECT
                t.""Id"",
                t.""Nombre"",
                t.""CodigoParte"",
                t.""Descripcion"",
                CASE
                    WHEN p.""Id"" IS NOT NULL AND p.""PrecioVenta"" > 0 AND (t.""PrecioVenta"" <= 0 OR t.""EsPrecioFallback"")
                        THEN p.""PrecioVenta""
                    ELSE t.""PrecioVenta""
                END AS ""PrecioVenta"",
                CASE
                    WHEN p.""Id"" IS NOT NULL AND p.""Costo"" > 0 AND (t.""Costo"" <= 0 OR t.""EsPrecioFallback"")
                        THEN p.""Costo""
                    ELSE t.""Costo""
                END AS ""Costo"",
                t.""StockActual"",
                t.""StockMinimo"",
                t.""Estado"",
                t.""Origen"",
                CASE
                    WHEN t.""Ubicacion"" <> '' THEN t.""Ubicacion""
                    ELSE COALESCE(p.""Ubicacion"", 'BODEGA PRINCIPAL')
                END AS ""Ubicacion"",
                CASE
                    WHEN t.""MarcaRepuesto"" <> '' THEN t.""MarcaRepuesto""
                    ELSE COALESCE(p.""MarcaRepuesto"", 'GENÉRICO')
                END AS ""MarcaRepuesto"",
                CASE
                    WHEN t.""MarcaVehiculo"" <> '' THEN t.""MarcaVehiculo""
                    ELSE COALESCE(p.""MarcaVehiculo"", 'MULTIMARCA')
                END AS ""MarcaVehiculo"",
                CASE
                    WHEN t.""Condicion"" <> '' THEN t.""Condicion""
                    ELSE COALESCE(p.""Condicion"", 'Nuevo')
                END AS ""Condicion"",
                CASE
                    WHEN t.""CategoriaId"" <> '00000000-0000-0000-0000-000000000000'::uuid THEN t.""CategoriaId""
                    ELSE COALESCE(p.""CategoriaId"", '00000000-0000-0000-0000-000000000000'::uuid)
                END AS ""CategoriaId"",
                TRUE
            FROM tmp_productos_carga t
            LEFT JOIN productos p
                ON p.""CodigoParte"" = t.""CodigoParte""
               AND p.""Origen"" = t.""Origen""
            ON CONFLICT (""CodigoParte"", ""Origen"") DO UPDATE SET
                ""Nombre"" = EXCLUDED.""Nombre"",
                ""Descripcion"" = CASE
                    WHEN EXCLUDED.""Descripcion"" <> '' THEN EXCLUDED.""Descripcion""
                    ELSE productos.""Descripcion""
                END,
                ""PrecioVenta"" = EXCLUDED.""PrecioVenta"",
                ""Costo"" = EXCLUDED.""Costo"",
                ""StockActual"" = EXCLUDED.""StockActual"",
                ""Estado"" = EXCLUDED.""Estado"",
                ""Ubicacion"" = EXCLUDED.""Ubicacion"",
                ""MarcaRepuesto"" = EXCLUDED.""MarcaRepuesto"",
                ""MarcaVehiculo"" = EXCLUDED.""MarcaVehiculo"",
                ""Condicion"" = EXCLUDED.""Condicion"",
                ""CategoriaId"" = EXCLUDED.""CategoriaId"",
                ""Activo"" = TRUE
            WHERE
                productos.""Nombre"" IS DISTINCT FROM EXCLUDED.""Nombre""
                OR productos.""Descripcion"" IS DISTINCT FROM (
                    CASE
                        WHEN EXCLUDED.""Descripcion"" <> '' THEN EXCLUDED.""Descripcion""
                        ELSE productos.""Descripcion""
                    END
                )
                OR productos.""PrecioVenta"" IS DISTINCT FROM EXCLUDED.""PrecioVenta""
                OR productos.""Costo"" IS DISTINCT FROM EXCLUDED.""Costo""
                OR productos.""StockActual"" IS DISTINCT FROM EXCLUDED.""StockActual""
                OR productos.""Estado"" IS DISTINCT FROM EXCLUDED.""Estado""
                OR productos.""Ubicacion"" IS DISTINCT FROM EXCLUDED.""Ubicacion""
                OR productos.""MarcaRepuesto"" IS DISTINCT FROM EXCLUDED.""MarcaRepuesto""
                OR productos.""MarcaVehiculo"" IS DISTINCT FROM EXCLUDED.""MarcaVehiculo""
                OR productos.""Condicion"" IS DISTINCT FROM EXCLUDED.""Condicion""
                OR productos.""CategoriaId"" IS DISTINCT FROM EXCLUDED.""CategoriaId""
                OR productos.""Activo"" IS DISTINCT FROM TRUE
            RETURNING (xmax = 0) AS es_insertado;";

        await using NpgsqlConnection connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            await using (NpgsqlCommand createCmd = new NpgsqlCommand(createTempTableSql, connection, transaction))
            {
                await createCmd.ExecuteNonQueryAsync(cancellationToken);
            }

            await using (NpgsqlBinaryImporter importer = await connection.BeginBinaryImportAsync(copyBinarySql, cancellationToken))
            {
                foreach (ProductoCargaMasivaRegistro registro in registros)
                {
                    await importer.StartRowAsync(cancellationToken);
                    await importer.WriteAsync(registro.Id, NpgsqlDbType.Uuid, cancellationToken);
                    await importer.WriteAsync(registro.Nombre, NpgsqlDbType.Varchar, cancellationToken);
                    await importer.WriteAsync(registro.CodigoParte, NpgsqlDbType.Varchar, cancellationToken);
                    await importer.WriteAsync(registro.Descripcion, NpgsqlDbType.Text, cancellationToken);
                    await importer.WriteAsync(registro.PrecioVenta, NpgsqlDbType.Numeric, cancellationToken);
                    await importer.WriteAsync(registro.Costo, NpgsqlDbType.Numeric, cancellationToken);
                    await importer.WriteAsync(registro.StockActual, NpgsqlDbType.Integer, cancellationToken);
                    await importer.WriteAsync(registro.StockMinimo, NpgsqlDbType.Integer, cancellationToken);
                    await importer.WriteAsync((int)registro.Estado, NpgsqlDbType.Integer, cancellationToken);
                    await importer.WriteAsync(registro.Origen, NpgsqlDbType.Varchar, cancellationToken);
                    await importer.WriteAsync(registro.Ubicacion, NpgsqlDbType.Varchar, cancellationToken);
                    await importer.WriteAsync(registro.MarcaRepuesto, NpgsqlDbType.Varchar, cancellationToken);
                    await importer.WriteAsync(registro.MarcaVehiculo, NpgsqlDbType.Varchar, cancellationToken);
                    await importer.WriteAsync(registro.Condicion, NpgsqlDbType.Varchar, cancellationToken);
                    await importer.WriteAsync(registro.CategoriaId, NpgsqlDbType.Uuid, cancellationToken);
                    await importer.WriteAsync(registro.EsPrecioFallback, NpgsqlDbType.Boolean, cancellationToken);
                }

                await importer.CompleteAsync(cancellationToken);
            }

            int insertados = 0;
            int actualizados = 0;

            await using (NpgsqlCommand upsertCmd = new NpgsqlCommand(upsertSql, connection, transaction))
            {
                upsertCmd.CommandTimeout = 180;
                await using NpgsqlDataReader reader = await upsertCmd.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    bool esInsertado = reader.GetBoolean(0);
                    if (esInsertado)
                    {
                        insertados++;
                    }
                    else
                    {
                        actualizados++;
                    }
                }
            }

            await transaction.CommitAsync(cancellationToken);

            int sinCambios = Math.Max(0, registros.Count - insertados - actualizados);
            return new ResultadoCargaMasivaLote(insertados, actualizados, sinCambios);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static IQueryable<Producto> AplicarFiltroOrigen(IQueryable<Producto> query, string? origen)
    {
        string? origenNormalizado = OrigenesInventario.NormalizarFiltro(origen);
        if (origenNormalizado is null)
        {
            return query;
        }

        if (OrigenesInventario.EsFiltroPropio(origenNormalizado))
        {
            return query.Where(p => p.Origen.ToUpper().StartsWith(OrigenesInventario.PrefijoPropio));
        }

        if (OrigenesInventario.EsFiltroTerceros(origenNormalizado))
        {
            return query.Where(p => !p.Origen.ToUpper().StartsWith(OrigenesInventario.PrefijoPropio));
        }

        return query.Where(p => p.Origen.ToUpper() == origenNormalizado);
    }

    private static Expression<Func<Producto, bool>> ConstruirPredicadoBusqueda(IReadOnlyList<string> terminos)
    {
        ParameterExpression parametro = Expression.Parameter(typeof(Producto), "p");
        Expression? cuerpo = null;

        foreach (string termino in terminos)
        {
            ConstantExpression constanteTermino = Expression.Constant(termino);
            Expression coincidenciaCampos = ConstruirCoincidenciaEnCampos(parametro, constanteTermino);
            cuerpo = cuerpo == null
                ? coincidenciaCampos
                : Expression.OrElse(cuerpo, coincidenciaCampos);
        }

        return Expression.Lambda<Func<Producto, bool>>(cuerpo ?? Expression.Constant(true), parametro);
    }

    private static Expression ConstruirCoincidenciaEnCampos(
        ParameterExpression parametro,
        ConstantExpression termino)
    {
        Expression nombre = ConstruirContainsInsensible(parametro, nameof(Producto.Nombre), termino);
        Expression codigoParte = ConstruirContainsInsensible(parametro, nameof(Producto.CodigoParte), termino);
        Expression marcaVehiculo = ConstruirContainsInsensible(parametro, nameof(Producto.MarcaVehiculo), termino);
        Expression marcaRepuesto = ConstruirContainsInsensible(parametro, nameof(Producto.MarcaRepuesto), termino);

        return Expression.OrElse(
            Expression.OrElse(nombre, codigoParte),
            Expression.OrElse(marcaVehiculo, marcaRepuesto));
    }

    private static Expression ConstruirContainsInsensible(
        ParameterExpression parametro,
        string nombrePropiedad,
        ConstantExpression termino)
    {
        MemberExpression propiedad = Expression.Property(parametro, nombrePropiedad);
        MethodCallExpression propiedadEnMinusculas = Expression.Call(propiedad, StringToLowerMethod);
        return Expression.Call(propiedadEnMinusculas, StringContainsMethod, termino);
    }
}
