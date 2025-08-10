using System.ComponentModel.DataAnnotations;

namespace Trello.Models
{
    public class AssignProjectDto
    {
        [Required(ErrorMessage = "Debe seleccionar un proyecto.")]
        public int ProjectId { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un usuario.")]
        public int UserId { get; set; }
    }
}