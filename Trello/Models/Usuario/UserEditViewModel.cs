using System.ComponentModel.DataAnnotations;

namespace Trello.Models
{
    public class UserEditViewModel
    {
        public int UserId { get; set; }


        [StringLength(100, ErrorMessage = "El nombre de usuario no puede exceder 100 caracteres")]
        [Display(Name = "Nombre de Usuario")]
        public string NombreUsuario { get; set; }

        [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string? Contrasena { get; set; }

        [EmailAddress(ErrorMessage = "El formato del email no es válido")]
        [StringLength(255, ErrorMessage = "El email no puede exceder 255 caracteres")]
        public string Email { get; set; }

        [StringLength(100, ErrorMessage = "El primer nombre no puede exceder 100 caracteres")]
        [Display(Name = "Primer Nombre")]
        public string PrimerNombre { get; set; }

        [StringLength(100, ErrorMessage = "El segundo nombre no puede exceder 100 caracteres")]
        [Display(Name = "Segundo Nombre")]
        public string? SegundoNombre { get; set; }

        [StringLength(100, ErrorMessage = "El primer apellido no puede exceder 100 caracteres")]
        [Display(Name = "Primer Apellido")]
        public string PrimerApellido { get; set; }

        [StringLength(100, ErrorMessage = "El segundo apellido no puede exceder 100 caracteres")]
        [Display(Name = "Segundo Apellido")]
        public string? SegundoApellido { get; set; }

        [StringLength(20, ErrorMessage = "El DNI no puede exceder 20 caracteres")]
        public string DNI { get; set; }

        [Range(1, 2, ErrorMessage = "Seleccione un sexo válido")]
        public int Sexo { get; set; }

        public int RolId { get; set; }




    }
}