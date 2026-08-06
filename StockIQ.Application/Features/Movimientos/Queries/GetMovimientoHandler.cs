using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Movimientos.Queries
{
    public class GetMovimientosHandler : IRequestHandler<GetMovimientosQuery, List<MovimientoDto>>
    {
        private readonly IStockIQDbContext _context;

        public GetMovimientosHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<List<MovimientoDto>> Handle(GetMovimientosQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Movimientos
                .Include(m => m.Producto)
                .AsQueryable();

            if (request.ProductoId.HasValue)
                query = query.Where(m => m.ProductoId == request.ProductoId.Value);

            return await query
                .OrderByDescending(m => m.FechaCreacion)
                .Select(m => new MovimientoDto
                {
                    Id = m.Id,
                    ProductoNombre = m.Producto.Nombre,
                    Tipo = m.Tipo.ToString(),
                    Cantidad = m.Cantidad,
                    Motivo = m.Motivo,
                    UsuarioResponsable = m.UsuarioResponsable,
                    FechaCreacion = m.FechaCreacion
                })
                .ToListAsync(cancellationToken);
        }
    }
}
