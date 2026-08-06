using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Proveedores.Commands
{
    public class EliminarProveedorHandler : IRequestHandler<EliminarProveedorCommand, bool>
    {
        private readonly IStockIQDbContext _context;

        public EliminarProveedorHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(EliminarProveedorCommand request, CancellationToken cancellationToken)
        {
            var proveedor = await _context.Proveedores
                .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (proveedor == null) return false;

            proveedor.Activo = false;
            proveedor.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
