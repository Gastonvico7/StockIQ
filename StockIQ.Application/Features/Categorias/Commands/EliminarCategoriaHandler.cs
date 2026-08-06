using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Categorias.Commands
{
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

            // RN02: baja lógica, no física
            categoria.Activo = false;
            categoria.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
