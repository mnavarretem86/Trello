using System;
using System.ComponentModel.DataAnnotations;

namespace Trello.Models
{
    public class CardViewModel
    {
        public int? CardId { get; set; } 

        [Required(ErrorMessage = "El ID de la lista es obligatorio.")]
        [Display(Name = "ID de la Lista")]
        public int ListId { get; set; }

        [Display(Name = "Título de la Tarjeta")]
        [Required(ErrorMessage = "El título de la tarjeta es obligatorio.")]
        [StringLength(255, ErrorMessage = "El título no puede exceder los 255 caracteres.")]
        public string Titulo { get; set; } = null!;

        [Display(Name = "Descripción")]
        public string? Descripcion { get; set; }

        [Display(Name = "Fecha de Vencimiento")]
        [DataType(DataType.Date)]
        public DateTime? FechaVencimiento { get; set; }

        [Display(Name = "Prioridad")]
        [StringLength(50)]
        public string? Prioridad { get; set; }

        [Display(Name = "Fecha de Creación")]
        public DateTime? FechaCreacion { get; set; }

        [Display(Name = "Fecha de Registro")]
        public DateTime? FechaRegistro { get; set; }

        [Display(Name = "Fecha de Modificación")]
        public DateTime? FechaModificacion { get; set; }

        [Display(Name = "Nombre de la Lista")]
        public string? ListaNombre { get; set; }

        [Required(ErrorMessage = "El ID del creador es obligatorio.")]
        [Display(Name = "ID del Creador")]
        public int CreadorUserId { get; set; }
    }
}
