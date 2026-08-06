using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockIQ.Domain.Entities
{
   public class Producto : BaseEntity
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public decimal Precio { get; set; }
        public int StockActual { get; set; }
        public int StockMinimo { get; set; }  // RN03
        public int StockMaximo { get; set; }  // RN03

        // ML.NET - predicción (diferencial StockIQ)
        public float DemandaPromedioDiaria { get; set; }

        // Claves foráneas
        public int CategoriaId { get; set; }
        public int ProveedorId { get; set; }

        // Navegación
        public Categoria Categoria { get; set; } = null!;
        public Proveedor Proveedor { get; set; } = null!;
        public ICollection<Movimiento> Movimientos { get; set; } = new List<Movimiento>();
    }
}
