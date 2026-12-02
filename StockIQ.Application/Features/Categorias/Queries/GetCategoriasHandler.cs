using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Categorias.Queries
{
    public class GetCategoriasHandler : IRequestHandler<GetCategoriasQuery, List<CategoriaDto>>
    {
        private readonly IStockIQDbContext _context;

        public GetCategoriasHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<List<CategoriaDto>> Handle(GetCategoriasQuery request, CancellationToken cancellationToken)
        {
            var incluirInactivos = request.IncluirInactivos;

            return await _context.Categorias
                .Where(c => incluirInactivos || c.Activo)
                .OrderBy(c => c.Nombre)
                .Select(c => new CategoriaDto
                {
                    Id = c.Id,
                    Nombre = c.Nombre,
                    Descripcion = c.Descripcion,
                    MesesGarantia = c.MesesGarantia,
                    Activo = c.Activo,
                    CantidadProductos = c.Productos.Count(p => p.Activo)
                })
                .ToListAsync(cancellationToken);
        }
    }
}