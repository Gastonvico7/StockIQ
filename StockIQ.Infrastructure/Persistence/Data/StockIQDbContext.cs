using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StockIQ.Domain.Entities;
using StockIQ.Application.Interfaces;


namespace StockIQ.Infrastructure.Persistence.Data
{
    public class StockIQDbContext : IdentityDbContext, IStockIQDbContext
    {
        public StockIQDbContext(DbContextOptions<StockIQDbContext> options)
            : base(options) { }

        public DbSet<Producto> Productos { get; set; }
        public DbSet<Categoria> Categorias { get; set; }
        public DbSet<Proveedor> Proveedores { get; set; }
        public DbSet<Movimiento> Movimientos { get; set; }
        public DbSet<Venta> Ventas { get; set; }
        public DbSet<VentaDetalle> VentaDetalles { get; set; }
        public DbSet<Pedido> Pedidos { get; set; }
        public DbSet<PedidoDetalle> PedidoDetalles { get; set; }
        public DbSet<PerfilUsuario> PerfilesUsuario { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Producto
            modelBuilder.Entity<Producto>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.Property(p => p.Codigo).IsRequired().HasMaxLength(50);
                entity.Property(p => p.Nombre).IsRequired().HasMaxLength(200);
                entity.Property(p => p.Precio).HasColumnType("decimal(18,2)");
                entity.HasOne(p => p.Categoria)
                      .WithMany(c => c.Productos)
                      .HasForeignKey(p => p.CategoriaId)
                      .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(p => p.Proveedor)
                      .WithMany(pr => pr.Productos)
                      .HasForeignKey(p => p.ProveedorId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Categoria
            modelBuilder.Entity<Categoria>(entity =>
            {
                entity.HasKey(c => c.Id);
                entity.Property(c => c.Nombre).IsRequired().HasMaxLength(100);
            });

            // Proveedor
            modelBuilder.Entity<Proveedor>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.Property(p => p.Nombre).IsRequired().HasMaxLength(200);
                entity.Property(p => p.Email).HasMaxLength(150);
            });

            // Movimiento
            modelBuilder.Entity<Movimiento>(entity =>
            {
                entity.HasKey(m => m.Id);
                entity.HasOne(m => m.Producto)
                      .WithMany(p => p.Movimientos)
                      .HasForeignKey(m => m.ProductoId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Venta
            modelBuilder.Entity<Venta>(entity =>
            {
                entity.HasKey(v => v.Id);
                entity.Property(v => v.Total).HasColumnType("decimal(18,2)");
            });

            // VentaDetalle
            modelBuilder.Entity<VentaDetalle>(entity =>
            {
                entity.HasKey(vd => vd.Id);
                entity.Property(vd => vd.PrecioUnitario).HasColumnType("decimal(18,2)");
                entity.HasOne(vd => vd.Venta)
                      .WithMany(v => v.Detalles)
                      .HasForeignKey(vd => vd.VentaId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(vd => vd.Producto)
                      .WithMany()
                      .HasForeignKey(vd => vd.ProductoId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Pedido
            modelBuilder.Entity<Pedido>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.HasOne(p => p.Proveedor)
                      .WithMany()
                      .HasForeignKey(p => p.ProveedorId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // PedidoDetalle
            modelBuilder.Entity<PedidoDetalle>(entity =>
            {
                entity.HasKey(pd => pd.Id);
                entity.HasOne(pd => pd.Pedido)
                      .WithMany(p => p.Detalles)
                      .HasForeignKey(pd => pd.PedidoId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(pd => pd.Producto)
                      .WithMany()
                      .HasForeignKey(pd => pd.ProductoId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // PerfilUsuario (datos personales del usuario del sistema)
            modelBuilder.Entity<PerfilUsuario>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.Property(p => p.UserId).IsRequired().HasMaxLength(450);
                entity.Property(p => p.Nombre).IsRequired().HasMaxLength(100);
                entity.Property(p => p.Apellido).IsRequired().HasMaxLength(100);
                entity.Property(p => p.Dni).IsRequired().HasMaxLength(10);
                entity.Property(p => p.Telefono).IsRequired().HasMaxLength(30);
                entity.Property(p => p.Domicilio).IsRequired().HasMaxLength(200);
                entity.HasIndex(p => p.UserId).IsUnique();
                entity.HasIndex(p => p.Dni).IsUnique();
            });
        }
    }
}