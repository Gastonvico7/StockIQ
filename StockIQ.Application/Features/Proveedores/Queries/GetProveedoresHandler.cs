using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Proveedores.Queries
{
    public class GetProveedoresHandler : IRequestHandler<GetProveedoresQuery, List<ProveedorDto>>
    {
        private readonly IStockIQDbContext _context;

        public GetProveedoresHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<List<ProveedorDto>> Handle(GetProveedoresQuery request, CancellationToken cancellationToken)
        {
            return await _context.Proveedores
                .Where(p => p.Activo)
                .Select(p => new ProveedorDto
                {
                    Id = p.Id,
                    Nombre = p.Nombre,
                    Telefono = p.Telefono,
                    Email = p.Email,
                    LeadTimeDias = p.LeadTimeDias,
                    Activo = p.Activo
                })
                .ToListAsync(cancellationToken);
        }
    }
}