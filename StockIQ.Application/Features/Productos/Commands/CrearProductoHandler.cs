using MediatR;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Entities;

namespace StockIQ.Application.Features.Productos.Commands
{
    public class CrearProductoHandler : IRequestHandler<CrearProductoCommand, int>
    {
        private readonly IStockIQDbContext _context;

        public CrearProductoHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<int> Handle(CrearProductoCommand request, CancellationToken cancellationToken)
        {
            var producto = new Producto
            {
                Codigo = request.Codigo,
                Nombre = request.Nombre,
                Descripcion = request.Descripcion,
                Precio = request.Precio,
                StockActual = request.StockActual,
                StockMinimo = request.StockMinimo,
                StockMaximo = request.StockMaximo,
                CategoriaId = request.CategoriaId,
                ProveedorId = request.ProveedorId
            };

            _context.Productos.Add(producto);
            await _context.SaveChangesAsync(cancellationToken);

            return producto.Id;
        }
    }
}