using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System;

namespace Trello.Models
{
    public class AssignmentManagementViewModel
    {
        public CardAssignmentCreateModel NewAssignment { get; set; } = new CardAssignmentCreateModel();
        public List<CardAssignmentViewModel> AllAssignments { get; set; } = new List<CardAssignmentViewModel>();
        public IEnumerable<SelectListItem> AvailableCards { get; set; } = new List<SelectListItem>();
        public IEnumerable<SelectListItem> AvailableUsers { get; set; } = new List<SelectListItem>();
    }

    public class CardAssignmentViewModel
    {
        public int CardAssignmentId { get; set; }
        public int CardId { get; set; }
        public string CardTitle { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; }
        public DateTime AssignmentDate { get; set; }
        public string ListName { get; set; }
        public int CreatorUserId { get; set; }
        public string CreatorUsername { get; set; }
    }

    public class CardAssignmentCreateModel
    {
        public int CardId { get; set; }
        public int UserId { get; set; }
        public DateTime? FechaAsignacion { get; set; }
    }
}
