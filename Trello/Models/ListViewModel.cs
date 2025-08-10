using System;
using System.ComponentModel.DataAnnotations;

namespace Trello.Models
{
    public class ListViewModel
    {
        public int? ListId { get; set; } 

        [Required(ErrorMessage = "El ID del tablero es obligatorio.")]
        [Display(Name = "ID del Tablero")]
        public int BoardId { get; set; }

        [Display(Name = "Nombre del Tablero")]
        public string? NombreTablero { get; set; } 

        [Required(ErrorMessage = "El nombre de la lista es obligatorio.")]
        [StringLength(255, ErrorMessage = "El nombre no puede exceder los 255 caracteres.")]
        [Display(Name = "Nombre de la Lista")]
        public string NombreLista { get; set; } = null!;

        [Display(Name = "Orden de visualización")]
        public int Orden { get; set; } = 0; 

        [Display(Name = "Fecha de Creación")]
        public DateTime? FechaCreacion { get; set; } 

        [Display(Name = "Fecha de Modificación")]
        public DateTime? FechaModificacion { get; set; }
    }
}