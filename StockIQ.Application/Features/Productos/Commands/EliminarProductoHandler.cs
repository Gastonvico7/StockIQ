using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Productos.Commands
{
    public class EliminarProductoHandler : IRequestHandler<EliminarProductoCommand, bool>
    {
        private readonly IStockIQDbContext _context;

        public EliminarProductoHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(EliminarProductoCommand request, CancellationToken cancellationToken)
        {
            var producto = await _context.Productos
                .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (producto == null) return false;

            // RN02: baja lógica
            producto.Activo = false;
            producto.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
