using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Pedidos.Queries
{
    public class GetPedidosHandler : IRequestHandler<GetPedidosQuery, List<PedidoDto>>
    {
        private readonly IStockIQDbContext _context;

        public GetPedidosHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<List<PedidoDto>> Handle(GetPedidosQuery request, CancellationToken cancellationToken)
        {
            return await _context.Pedidos
                .Include(p => p.Proveedor)
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.Producto)
                .OrderByDescending(p => p.FechaCreacion)
                .Select(p => new PedidoDto
                {
                    Id = p.Id,
                    ProveedorNombre = p.Proveedor.Nombre,
                    Estado = p.Estado.ToString(),
                    Observaciones = p.Observaciones,
                    UsuarioSolicitante = p.UsuarioSolicitante,
                    FechaCreacion = p.FechaCreacion,
                    Detalles = p.Detalles.Select(d => new PedidoDetalleDto
                    {
                        ProductoNombre = d.Producto.Nombre,
                        CantidadSolicitada = d.CantidadSolicitada,
                        CantidadRecibida = d.CantidadRecibida
                    }).ToList()
                })
                .ToListAsync(cancellationToken);
        }
    }
}
