using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Categorias.Commands
{
    // Desactiva la categoría (baja lógica). Nunca se borra de la base.
    public class EliminarCategoriaHandler : IRequestHandler<EliminarCategoriaCommand, bool>
    {
        private readonly IStockIQDbContext _context;

        public EliminarCategoriaHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(EliminarCategoriaCommand request, CancellationToken cancellationToken)
        {
            var categoria = await _context.Categorias
                .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

            if (categoria == null) return false;

            var productosActivos = await _context.Productos
                .CountAsync(p => p.CategoriaId == request.Id && p.Activo, cancellationToken);

            if (productosActivos > 0)
                throw new InvalidOperationException(
                    $"No se puede desactivar: la categoría tiene {productosActivos} producto(s) activo(s). " +
                    "Desactivá o cambiá esos productos primero.");

            categoria.Activo = false;
            categoria.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}