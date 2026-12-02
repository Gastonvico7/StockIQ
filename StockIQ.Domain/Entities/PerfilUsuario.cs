namespace StockIQ.Domain.Entities
{
    public class PerfilUsuario : BaseEntity
    {
        public string UserId { get; set; } = string.Empty;   // Id del usuario de Identity
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Dni { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string Domicilio { get; set; } = string.Empty;
    }
}