using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Proveedores.Commands
{
    public class ActualizarProveedorHandler : IRequestHandler<ActualizarProveedorCommand, bool>
    {
        private readonly IStockIQDbContext _context;

        public ActualizarProveedorHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(ActualizarProveedorCommand request, CancellationToken cancellationToken)
        {
            var proveedor = await _context.Proveedores
                .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (proveedor == null) return false;

            proveedor.Nombre = request.Nombre;
            proveedor.Telefono = request.Telefono;
            proveedor.Email = request.Email;
            proveedor.LeadTimeDias = request.LeadTimeDias;
            proveedor.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}