// Models/UserListViewModel.cs
namespace Trello.Models.Usuario
{
    public class UserListViewModel
    {
        public int UserId { get; set; }
        public string Username { get; set; }
        public string NombreCompleto { get; set; }
        public int RolId { get; set; }

        public string Rol { get; set; }


    }
}