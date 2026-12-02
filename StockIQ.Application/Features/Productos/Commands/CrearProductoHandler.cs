using MediatR;
using Microsoft.EntityFrameworkCore;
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
            var proveedorId = request.ProveedorId;

            // Si no se indica proveedor, se usa uno genérico (se crea la primera vez)
            if (proveedorId == 0)
            {
                var sinProveedor = await _context.Proveedores
                    .FirstOrDefaultAsync(p => p.Nombre == "Sin proveedor", cancellationToken);

                if (sinProveedor == null)
                {
                    sinProveedor = new Proveedor { Nombre = "Sin proveedor" };
                    _context.Proveedores.Add(sinProveedor);
                    await _context.SaveChangesAsync(cancellationToken);
                }

                proveedorId = sinProveedor.Id;
            }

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
                ProveedorId = proveedorId
            };

            _context.Productos.Add(producto);
            await _context.SaveChangesAsync(cancellationToken);

            return producto.Id;
        }
    }
}