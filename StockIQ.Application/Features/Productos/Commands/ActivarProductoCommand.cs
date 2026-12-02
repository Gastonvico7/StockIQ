using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Productos.Commands
{
    public class ActivarProductoCommand : IRequest<bool>
    {
        public int Id { get; set; }
    }

    public class ActivarProductoHandler : IRequestHandler<ActivarProductoCommand, bool>
    {
        private readonly IStockIQDbContext _context;

        public ActivarProductoHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(ActivarProductoCommand request, CancellationToken cancellationToken)
        {
            var producto = await _context.Productos
                .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (producto == null) return false;

            producto.Activo = true;
            producto.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}