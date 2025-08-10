using System.ComponentModel.DataAnnotations;

namespace Trello.Models
{
    public class UserAuthResult
    {
        public int UserId { get; set; }
        public int RolId { get; set; }
        public string Username { get; set; }
        public string PrimerNombre { get; set; }
    }
}