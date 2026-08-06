using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockIQ.Domain.Entities
{
    public class Categoria : BaseEntity
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int MesesGarantia { get; set; } // RN23: duración de garantía por categoría

        // Navegación
        public ICollection<Producto> Productos { get; set; } = new List<Producto>();
    }
}
