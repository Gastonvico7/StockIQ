using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Categorias.Commands
{
    public class ActivarCategoriaCommand : IRequest<bool>
    {
        public int Id { get; set; }
    }

    public class ActivarCategoriaHandler : IRequestHandler<ActivarCategoriaCommand, bool>
    {
        private readonly IStockIQDbContext _context;

        public ActivarCategoriaHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(ActivarCategoriaCommand request, CancellationToken cancellationToken)
        {
            var categoria = await _context.Categorias
                .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

            if (categoria == null) return false;

            categoria.Activo = true;
            categoria.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}