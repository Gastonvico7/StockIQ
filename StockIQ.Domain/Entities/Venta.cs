using StockIQ.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockIQ.Domain.Entities
{
    public class Venta : BaseEntity
    {
        public string? ClienteNombre { get; set; }
        public EstadoVenta Estado { get; set; } = EstadoVenta.Activa; // RN15
        public decimal Total { get; set; }
        public string UsuarioVendedor { get; set; } = string.Empty; // RN30

        // Navegación
        public ICollection<VentaDetalle> Detalles { get; set; } = new List<VentaDetalle>();
       public string Canal { get; set; } = "Mostrador"; // Mostrador, MercadoLibre, Empretienda
    }

 }
