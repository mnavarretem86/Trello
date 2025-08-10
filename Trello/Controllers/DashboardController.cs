using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Data;
using Trello.Models;

namespace Trello.Controllers
{
    public class DashboardController : Controller
    {
        private readonly IConfiguration _configuration;

        public DashboardController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            var detalles = new List<ProjectFlowDetailViewModel>();

            using (SqlConnection con = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
            {
                using (SqlCommand cmd = new SqlCommand("USP_AllProjectsFlowDetails", con))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    con.Open();

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            detalles.Add(new ProjectFlowDetailViewModel
                            {
                                ProjectId = dr.GetInt32(dr.GetOrdinal("ProjectId")),
                                NombreProyecto = dr.GetString(dr.GetOrdinal("NombreProyecto")),
                                BoardId = dr.GetInt32(dr.GetOrdinal("BoardId")),
                                NombreTablero = dr.GetString(dr.GetOrdinal("NombreTablero")),
                                DescripcionTablero = dr.IsDBNull(dr.GetOrdinal("DescripcionTablero")) ? null : dr.GetString(dr.GetOrdinal("DescripcionTablero")),
                                ListId = dr.GetInt32(dr.GetOrdinal("ListId")),
                                NombreLista = dr.GetString(dr.GetOrdinal("NombreLista")),
                                OrdenLista = dr.GetInt32(dr.GetOrdinal("OrdenLista")),
                                CardId = dr.GetInt32(dr.GetOrdinal("CardId")),
                                TituloCard = dr.GetString(dr.GetOrdinal("TituloCard")),
                                DescripcionCard = dr.IsDBNull(dr.GetOrdinal("DescripcionCard")) ? null : dr.GetString(dr.GetOrdinal("DescripcionCard")),
                                FechaVencimiento = dr.IsDBNull(dr.GetOrdinal("FechaVencimiento")) ? (DateTime?)null : dr.GetDateTime(dr.GetOrdinal("FechaVencimiento")),
                                Prioridad = dr.IsDBNull(dr.GetOrdinal("Prioridad")) ? null : dr.GetString(dr.GetOrdinal("Prioridad")),
                                CardAssignmentId = dr.GetInt32(dr.GetOrdinal("CardAssignmentId")),
                                FechaAsignacion = dr.GetDateTime(dr.GetOrdinal("FechaAsignacion")),
                                UserIdAsignado = dr.GetInt32(dr.GetOrdinal("UserIdAsignado")),
                                UsernameAsignado = dr.GetString(dr.GetOrdinal("UsernameAsignado"))
                            });
                        }
                    }
                }
            }

            return View(detalles);
        }
    }
}
