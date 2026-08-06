using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Categorias.Commands
{
    public class ActualizarCategoriaHandler : IRequestHandler<ActualizarCategoriaCommand, bool>
    {
        private readonly IStockIQDbContext _context;

        public ActualizarCategoriaHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(ActualizarCategoriaCommand request, CancellationToken cancellationToken)
        {
            var categoria = await _context.Categorias
                .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

            if (categoria == null) return false;

            categoria.Nombre = request.Nombre;
            categoria.Descripcion = request.Descripcion;
            categoria.MesesGarantia = request.MesesGarantia;
            categoria.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}