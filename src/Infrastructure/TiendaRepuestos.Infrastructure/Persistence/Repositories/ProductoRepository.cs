namespace TiendaRepuestos.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using TiendaRepuestos.Domain.Common;
using TiendaRepuestos.Domain.Entities;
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
    public async Task<IEnumerable<Producto>> SearchAsync(string searchTerm, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return await _context.Productos
                .AsNoTracking()
                .Where(p => p.Activo)
                .OrderBy(p => p.Nombre)
                .Take(20)
                .ToListAsync(cancellationToken);
        }

        string term = searchTerm.Trim().ToUpper();

        return await _context.Productos
            .AsNoTracking()
            .Where(p => p.Activo &&
                       (p.Nombre.ToUpper().Contains(term) || p.CodigoParte.ToUpper().Contains(term)))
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
