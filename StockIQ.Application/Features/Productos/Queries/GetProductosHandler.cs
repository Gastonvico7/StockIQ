using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Productos.Queries
{
    public class GetProductosHandler : IRequestHandler<GetProductosQuery, List<ProductoDto>>
    {
        private readonly IStockIQDbContext _context;

        public GetProductosHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<List<ProductoDto>> Handle(GetProductosQuery request, CancellationToken cancellationToken)
        {
            return await _context.Productos
                .Where(p => p.Activo)
                .Select(p => new ProductoDto
                {
                    Id = p.Id,
                    Codigo = p.Codigo,
                    Nombre = p.Nombre,
                    Descripcion = p.Descripcion,
                    Precio = p.Precio,
                    StockActual = p.StockActual,
                    StockMinimo = p.StockMinimo,
                    StockMaximo = p.StockMaximo,
                    CategoriaNombre = p.Categoria.Nombre,
                    ProveedorNombre = p.Proveedor.Nombre,
                    Activo = p.Activo
                })
                .ToListAsync(cancellationToken);
        }
    }
}
