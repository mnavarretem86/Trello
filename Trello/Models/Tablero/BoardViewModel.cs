using System;
using System.ComponentModel.DataAnnotations;

namespace Trello.Models
{
    public class BoardViewModel
    {
        public int? BoardId { get; set; }

        [Required(ErrorMessage = "El proyecto es obligatorio.")]
        [Display(Name = "Proyecto")]
        public int ProjectId { get; set; }

        [Display(Name = "Nombre del Proyecto")]
        public string? NombreProyecto { get; set; }

        [Required(ErrorMessage = "El nombre del tablero es obligatorio.")]
        [StringLength(255)]
        [Display(Name = "Nombre del Tablero")]
        public string NombreTablero { get; set; } = null!;

        [Display(Name = "Descripción")]
        public string? Descripcion { get; set; }

        [Display(Name = "Fecha de creación")]
        public DateTime? FechaCreacion { get; set; }

        [Display(Name = "Fecha de registro")]
        public DateTime? FechaRegistro { get; set; }

        [Display(Name = "Fecha de modificación")]
        public DateTime? FechaModificacion { get; set; }
    }
}
