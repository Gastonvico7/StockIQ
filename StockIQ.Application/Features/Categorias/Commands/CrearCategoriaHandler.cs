using MediatR;
using StockIQ.Domain.Entities;
using StockIQ.Application.Interfaces;





namespace StockIQ.Application.Features.Categorias.Commands
    {
        public class CrearCategoriaHandler : IRequestHandler<CrearCategoriaCommand, int>
        {
            private readonly IStockIQDbContext _context;

            public CrearCategoriaHandler(IStockIQDbContext context)
            {
                _context = context;
            }

            public async Task<int> Handle(CrearCategoriaCommand request, CancellationToken cancellationToken)
            {
                var categoria = new Categoria
                {
                    Nombre = request.Nombre,
                    Descripcion = request.Descripcion,
                    MesesGarantia = request.MesesGarantia
                };

                _context.Categorias.Add(categoria);
                await _context.SaveChangesAsync(cancellationToken);

                return categoria.Id;
            }
        }
    }

