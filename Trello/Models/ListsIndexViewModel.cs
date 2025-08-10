using System.Collections.Generic;

namespace Trello.Models
{
    public class ListsIndexViewModel
    {
        public int? SelectedBoardId { get; set; }
        public List<BoardViewModel> UserBoards { get; set; } = new List<BoardViewModel>();
        public List<ListViewModel> BoardLists { get; set; } = new List<ListViewModel>();
        public string? SelectedBoardName { get; set; } 
    }
}