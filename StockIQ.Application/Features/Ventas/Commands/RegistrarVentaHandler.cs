using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Entities;
using StockIQ.Domain.Enums;

namespace StockIQ.Application.Features.Ventas.Commands
{
    public class RegistrarVentaHandler : IRequestHandler<RegistrarVentaCommand, int>
    {
        private readonly IStockIQDbContext _context;

        public RegistrarVentaHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<int> Handle(RegistrarVentaCommand request, CancellationToken cancellationToken)
        {
            var venta = new Venta
            {
                ClienteNombre = request.ClienteNombre,
                UsuarioVendedor = request.UsuarioVendedor,
                Estado = EstadoVenta.Activa,
                Total = 0
            };

            decimal total = 0;

            foreach (var detalle in request.Detalles)
            {
                var producto = await _context.Productos
                    .FirstOrDefaultAsync(p => p.Id == detalle.ProductoId, cancellationToken);

                if (producto == null)
                    throw new Exception($"Producto {detalle.ProductoId} no encontrado.");

                // RN12: no se puede vender sin stock disponible
                if (producto.StockActual < detalle.Cantidad)
                    throw new Exception($"Stock insuficiente para '{producto.Nombre}'. Stock disponible: {producto.StockActual}.");

                // Descontar stock
                producto.StockActual -= detalle.Cantidad;
                producto.FechaModificacion = DateTime.UtcNow;

                // Registrar movimiento de egreso (RN13)
                _context.Movimientos.Add(new Movimiento
                {
                    ProductoId = producto.Id,
                    Tipo = TipoMovimiento.Egreso,
                    Cantidad = detalle.Cantidad,
                    Motivo = "Venta",
                    UsuarioResponsable = request.UsuarioVendedor
                });

                var subtotal = producto.Precio * detalle.Cantidad;
                total += subtotal;

                venta.Detalles.Add(new VentaDetalle
                {
                    ProductoId = producto.Id,
                    Cantidad = detalle.Cantidad,
                    PrecioUnitario = producto.Precio
                });
            }

            venta.Total = total;
            _context.Ventas.Add(venta);
            await _context.SaveChangesAsync(cancellationToken);

            return venta.Id;
        }
    }
}
