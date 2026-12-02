using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Ventas.Queries
{
    public class GetVentasHandler : IRequestHandler<GetVentasQuery, List<VentaDto>>
    {
        private readonly IStockIQDbContext _context;

        public GetVentasHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<List<VentaDto>> Handle(GetVentasQuery request, CancellationToken cancellationToken)
        {
            var query = _context.Ventas
                .Include(v => v.Detalles)
                    .ThenInclude(d => d.Producto)
                .AsQueryable();

            if (request.FechaDesde.HasValue)
                query = query.Where(v => v.FechaCreacion >= request.FechaDesde.Value);

            if (request.FechaHasta.HasValue)
                query = query.Where(v => v.FechaCreacion <= request.FechaHasta.Value);

            return await query
                .OrderByDescending(v => v.FechaCreacion)
                .Select(v => new VentaDto
                {
                    Id = v.Id,
                    ClienteNombre = v.ClienteNombre,
                    Estado = v.Estado.ToString(),
                    Canal = v.Canal.ToString(),
                    Total = v.Total,
                    UsuarioVendedor = v.UsuarioVendedor,
                    FechaCreacion = v.FechaCreacion,
                    Detalles = v.Detalles.Select(d => new VentaDetalleDto
                    {
                        ProductoNombre = d.Producto.Nombre,
                        Cantidad = d.Cantidad,
                        PrecioUnitario = d.PrecioUnitario,
                        Subtotal = d.Cantidad * d.PrecioUnitario
                    }).ToList()
                })
                .ToListAsync(cancellationToken);
        }
    }
}