using System;
using System.ComponentModel.DataAnnotations;

namespace Trello.Models
{
    public class ProjectViewModel
    {
        public int? ProjectId { get; set; } 

        [Required(ErrorMessage = "El nombre del proyecto es obligatorio.")]
        [StringLength(255, ErrorMessage = "El nombre no puede exceder los 255 caracteres.")]
        public string Nombre { get; set; }

        [StringLength(5000, ErrorMessage = "La descripción no puede exceder los 5000 caracteres.")]
        public string Descripcion { get; set; }
    }
}