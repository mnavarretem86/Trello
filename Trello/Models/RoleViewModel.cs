using System;

namespace Trello.Models
{
    public class RoleViewModel
    {
        public int RolId { get; set; }
        public string Rol { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime FechaModificacion { get; set; }
    }
}
