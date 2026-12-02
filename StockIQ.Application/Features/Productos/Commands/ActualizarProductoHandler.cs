using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Productos.Commands
{
    public class ActualizarProductoHandler : IRequestHandler<ActualizarProductoCommand, bool>
    {
        private readonly IStockIQDbContext _context;

        public ActualizarProductoHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(ActualizarProductoCommand request, CancellationToken cancellationToken)
        {
            var producto = await _context.Productos
                .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

            if (producto == null) return false;

            producto.Codigo = request.Codigo;
            producto.Nombre = request.Nombre;
            producto.Descripcion = request.Descripcion;
            producto.Precio = request.Precio;
            producto.StockActual = request.StockActual;
            producto.StockMinimo = request.StockMinimo;
            producto.StockMaximo = request.StockMaximo;
            producto.CategoriaId = request.CategoriaId;
            producto.ProveedorId = request.ProveedorId;
            producto.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}