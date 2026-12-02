using StockIQ.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace StockIQ.Application.Interfaces
{
    public interface IStockIQDbContext
    {
        DbSet<Categoria> Categorias { get; set; }
        DbSet<Proveedor> Proveedores { get; set; }
        DbSet<Producto> Productos { get; set; }
        DbSet<Movimiento> Movimientos { get; set; }
        DbSet<Venta> Ventas { get; set; }
        DbSet<VentaDetalle> VentaDetalles { get; set; }
        DbSet<Pedido> Pedidos { get; set; }
        DbSet<PedidoDetalle> PedidoDetalles { get; set; }
        DbSet<PerfilUsuario> PerfilesUsuario { get; set; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}