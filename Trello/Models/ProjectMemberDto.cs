namespace Trello.Models
{
    public class ProjectMemberDto
    {
        public int? ProjectMemberId { get; set; }  
        public int ProjectId { get; set; }
        public int UserId { get; set; }
        public int RolId { get; set; }
        public int Accion { get; set; }     
    }
}
