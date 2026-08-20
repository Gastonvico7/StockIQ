using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Entities;
using StockIQ.Domain.Enums;

namespace StockIQ.Application.Features.Webhooks.Commands
{
    public class ProcesarVentaExternaHandler : IRequestHandler<ProcesarVentaExternaCommand, bool>
    {
        private readonly IStockIQDbContext _context;

        public ProcesarVentaExternaHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(ProcesarVentaExternaCommand request, CancellationToken cancellationToken)
        {
            var venta = new Venta
            {
                ClienteNombre = $"Venta {request.Canal} #{request.OrdenId}",
                UsuarioVendedor = request.Canal,
                Canal = request.Canal,
                Estado = EstadoVenta.Activa,
                Total = 0
            };

            decimal total = 0;

            foreach (var item in request.Items)
            {
                // Buscar producto por código (SKU)
                var producto = await _context.Productos
                    .FirstOrDefaultAsync(p => p.Codigo == item.CodigoProducto && p.Activo, cancellationToken);

                if (producto == null)
                {
                    // Si no encuentra el producto por SKU, lo registra igual pero sin descontar stock
                    // para no perder la venta — se puede revisar manualmente
                    continue;
                }

                // RN12: verificar stock disponible
                if (producto.StockActual < item.Cantidad)
                {
                    throw new Exception($"Stock insuficiente para '{producto.Nombre}'. " +
                        $"Stock disponible: {producto.StockActual}, solicitado: {item.Cantidad}.");
                }

                // Descontar stock
                producto.StockActual -= item.Cantidad;
                producto.FechaModificacion = DateTime.UtcNow;

                // Registrar movimiento de egreso con referencia al canal
                _context.Movimientos.Add(new Movimiento
                {
                    ProductoId = producto.Id,
                    Tipo = TipoMovimiento.Egreso,
                    Cantidad = item.Cantidad,
                    Motivo = $"Venta {request.Canal} #{request.OrdenId}",
                    UsuarioResponsable = request.Canal
                });

                var subtotal = producto.Precio * item.Cantidad;
                total += subtotal;

                venta.Detalles.Add(new VentaDetalle
                {
                    ProductoId = producto.Id,
                    Cantidad = item.Cantidad,
                    PrecioUnitario = producto.Precio
                });
            }

            venta.Total = total;
            _context.Ventas.Add(venta);
            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}
