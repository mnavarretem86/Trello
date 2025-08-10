using System.ComponentModel.DataAnnotations;

namespace Trello.Models.Usuario
{
    public class UserViewModel
    {
        [Required(ErrorMessage = "El nombre de usuario es obligatorio")]
        [StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
        public string NombreUsuario { get; set; }

        [Required(ErrorMessage = "El email es obligatorio")]
        [EmailAddress(ErrorMessage = "Formato de email inválido")]
        [StringLength(255, ErrorMessage = "Máximo 255 caracteres")]
        public string Email { get; set; }

        [Required(ErrorMessage = "La contraseña es obligatoria")]
        [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
        [DataType(DataType.Password)]
        public string Contrasena { get; set; }

        [Required(ErrorMessage = "El primer nombre es obligatorio")]
        [StringLength(100)]
        [Display(Name = "Primer Nombre")]
        public string PrimerNombre { get; set; }

        [StringLength(100)]
        public string SegundoNombre { get; set; }

        [Required(ErrorMessage = "El primer apellido es obligatorio")]
        [StringLength(100)]
        public string PrimerApellido { get; set; }

        [StringLength(100)]
        public string SegundoApellido { get; set; }

        [Required(ErrorMessage = "El DNI es obligatorio")]
        [StringLength(100)]
        public string DNI { get; set; }

        [Required(ErrorMessage = "El sexo es obligatorio")]
        [Range(1, 2, ErrorMessage = "Sexo debe ser 1 o 2")]
        public int Sexo { get; set; }

        public int RolId { get; set; }

    }
}
