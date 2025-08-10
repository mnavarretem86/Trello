using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;

namespace Trello.Models
{
    public class ProjectMemberViewModel
    {
        public int ProjectId { get; set; }
        public int UserId { get; set; }

        public List<SelectListItem> Proyectos { get; set; }
        public List<SelectListItem> Usuarios { get; set; }
    }
}