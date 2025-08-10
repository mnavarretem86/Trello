using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Trello.Models;

namespace Trello.Controllers
{
    public class AsignacionesController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<AsignacionesController> _logger;

        public AsignacionesController(IConfiguration configuration, ILogger<AsignacionesController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        private async Task<List<SelectListItem>> ObtenerProyectosAsync()
        {
            var proyectos = new List<SelectListItem>();
            try
            {
                using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("SELECT ProjectId, Nombre FROM Tbl_Projects ORDER BY Nombre", conn);
                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    proyectos.Add(new SelectListItem
                    {
                        Value = reader["ProjectId"].ToString(),
                        Text = reader["Nombre"].ToString()
                    });
                }
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Error al obtener lista de proyectos");
            }
            return proyectos;
        }

        private async Task<List<SelectListItem>> ObtenerUsuariosAsync()
        {
            var usuarios = new List<SelectListItem>();
            try
            {
                using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand(
                    "SELECT UserId, CONCAT_WS(' ', PrimerNombre, PrimerApellido) AS NombreCompleto FROM Tbl_Users ORDER BY PrimerNombre, PrimerApellido",
                    conn);
                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    usuarios.Add(new SelectListItem
                    {
                        Value = reader["UserId"].ToString(),
                        Text = reader["NombreCompleto"].ToString()
                    });
                }
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Error al obtener lista de usuarios");
            }
            return usuarios;
        }

        [HttpGet]
        public async Task<IActionResult> Asignar()
        {
            var model = new ProjectMemberViewModel
            {
                Proyectos = await ObtenerProyectosAsync(),
                Usuarios = await ObtenerUsuariosAsync()
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Asignar(AssignProjectDto dto)
        {
            if (!ModelState.IsValid)
            {
                var model = new ProjectMemberViewModel
                {
                    Proyectos = await ObtenerProyectosAsync(),
                    Usuarios = await ObtenerUsuariosAsync()
                };
                return View(model);
            }

            try
            {
                int rolId;
                using (var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                using (var cmd = new SqlCommand("SELECT RolId FROM Tbl_Users WHERE UserId = @UserId", conn))
                {
                    cmd.Parameters.AddWithValue("@UserId", dto.UserId);
                    await conn.OpenAsync();
                    var result = await cmd.ExecuteScalarAsync();
                    if (result == null)
                    {
                        ModelState.AddModelError(nameof(dto.UserId), "Usuario no válido.");
                        var model = new ProjectMemberViewModel
                        {
                            Proyectos = await ObtenerProyectosAsync(),
                            Usuarios = await ObtenerUsuariosAsync()
                        };
                        return View(model);
                    }
                    rolId = (int)result;
                }

                using (var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                using (var cmd = new SqlCommand("USP_AssignProjectMember", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Accion", 1);
                    cmd.Parameters.AddWithValue("@ProjectId", dto.ProjectId);
                    cmd.Parameters.AddWithValue("@UserId", dto.UserId);
                    cmd.Parameters.AddWithValue("@RolId", rolId);
                    await conn.OpenAsync();
                    await cmd.ExecuteNonQueryAsync();
                }

                TempData["SuccessMessage"] = "Proyecto asignado correctamente al usuario.";
                return RedirectToAction(nameof(Asignar));
            }
            catch (SqlException ex) when (ex.Number >= 51000 && ex.Number <= 51099)
            {
                _logger.LogWarning(ex, "Error de validación al asignar proyecto");
                ModelState.AddModelError(string.Empty, ex.Message);
                var model = new ProjectMemberViewModel
                {
                    Proyectos = await ObtenerProyectosAsync(),
                    Usuarios = await ObtenerUsuariosAsync()
                };
                return View(model);
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al asignar proyecto");
                ModelState.AddModelError(string.Empty, "Ocurrió un error al asignar el proyecto. Por favor intente nuevamente.");
                var model = new ProjectMemberViewModel
                {
                    Proyectos = await ObtenerProyectosAsync(),
                    Usuarios = await ObtenerUsuariosAsync()
                };
                return View(model);
            }
        }
    }
}