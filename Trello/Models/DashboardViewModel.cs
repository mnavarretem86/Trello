namespace Trello.Models
{
    public class ProjectFlowDetailViewModel
    {
        public int ProjectId { get; set; }
        public string NombreProyecto { get; set; }

        public int BoardId { get; set; }
        public string NombreTablero { get; set; }
        public string DescripcionTablero { get; set; }

        public int ListId { get; set; }
        public string NombreLista { get; set; }
        public int OrdenLista { get; set; }

        public int CardId { get; set; }
        public string TituloCard { get; set; }
        public string DescripcionCard { get; set; }
        public DateTime? FechaVencimiento { get; set; }
        public string Prioridad { get; set; }

        public int CardAssignmentId { get; set; }
        public DateTime FechaAsignacion { get; set; }

        public int UserIdAsignado { get; set; }
        public string UsernameAsignado { get; set; }
    }
}
