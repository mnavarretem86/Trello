using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Data;
using System.Diagnostics;
using Trello.Models;
namespace Trello.Controllers
{
    [Authorize] 
    public class BoardsController : Controller
    {
        private readonly IConfiguration _config;
        private readonly ILogger<BoardsController> _logger;

        public BoardsController(IConfiguration config, ILogger<BoardsController> logger)
        {
            _config = config;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var lista = new List<BoardViewModel>();

            try
            {
                var userIdClaim = User.FindFirst("UserId");
                var rolIdClaim = User.FindFirst("RolId");

                if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                {
                    _logger.LogWarning("UserId claim no encontrado o inválido.");
                    return Unauthorized();
                }
                ViewBag.RolId = rolIdClaim?.Value;

                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_BOARDS", conn);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Accion", 3);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@BoardId", DBNull.Value);
                cmd.Parameters.AddWithValue("@ProjectId", DBNull.Value);
                cmd.Parameters.AddWithValue("@NombreTablero", DBNull.Value);
                cmd.Parameters.AddWithValue("@Descripcion", DBNull.Value);

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    lista.Add(new BoardViewModel
                    {
                        BoardId = reader.GetInt32(reader.GetOrdinal("BoardId")),
                        ProjectId = reader.GetInt32(reader.GetOrdinal("ProjectId")),
                        NombreProyecto = reader.GetString(reader.GetOrdinal("Nombre")),
                        NombreTablero = reader.GetString(reader.GetOrdinal("NombreTablero")),
                        Descripcion = reader.IsDBNull(reader.GetOrdinal("Descripcion")) ? null : reader.GetString(reader.GetOrdinal("Descripcion")),
                        FechaCreacion = reader.GetDateTime(reader.GetOrdinal("FechaCreacion")),
                        FechaRegistro = reader.GetDateTime(reader.GetOrdinal("FechaRegistro")),
                        FechaModificacion = reader.GetDateTime(reader.GetOrdinal("FechaModificacion"))
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al listar los tableros.");
                return ErrorView();
            }

            return View(lista);
        }
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var rolIdClaim = User.FindFirst("RolId");
            ViewBag.RolId = rolIdClaim?.Value;

            ViewBag.Proyectos = await ObtenerProyectosAsync();
            return View(new BoardViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BoardViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Proyectos = await ObtenerProyectosAsync();
                return View(model);
            }

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_BOARDS", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@Accion", 1); 
                cmd.Parameters.AddWithValue("@ProjectId", model.ProjectId);
                cmd.Parameters.AddWithValue("@NombreTablero", model.NombreTablero);
                cmd.Parameters.AddWithValue("@Descripcion", string.IsNullOrWhiteSpace(model.Descripcion) ? (object)DBNull.Value : model.Descripcion);
                cmd.Parameters.AddWithValue("@BoardId", DBNull.Value); 

                await conn.OpenAsync();
                await cmd.ExecuteNonQueryAsync(); 

                TempData["SuccessMessage"] = "Tablero creado correctamente.";
                return RedirectToAction("Index");
            }
            catch (SqlException ex) when (ex.Number >= 52000 && ex.Number <= 52099)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                _logger.LogWarning(ex, "Error de validación al crear tablero");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear el tablero.");
                ModelState.AddModelError(string.Empty, "Error inesperado.");
            }

            ViewBag.Proyectos = await ObtenerProyectosAsync();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            BoardViewModel? model = null;

            var rolIdClaim = User.FindFirst("RolId");
            ViewBag.RolId = rolIdClaim?.Value;

            var userIdClaim = User.FindFirst("UserId");
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                _logger.LogWarning("UserId claim no encontrado o inválido para edición.");
                return Unauthorized();
            }

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_BOARDS", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@Accion", 4);    
                cmd.Parameters.AddWithValue("@BoardId", id);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@ProjectId", DBNull.Value);
                cmd.Parameters.AddWithValue("@NombreTablero", DBNull.Value);
                cmd.Parameters.AddWithValue("@Descripcion", DBNull.Value);

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    model = new BoardViewModel
                    {
                        BoardId = id,
                        ProjectId = reader.GetInt32(reader.GetOrdinal("ProjectId")),
                        NombreProyecto = reader.GetString(reader.GetOrdinal("Nombre")), 
                        NombreTablero = reader.GetString(reader.GetOrdinal("NombreTablero")),
                        Descripcion = reader.IsDBNull(reader.GetOrdinal("Descripcion")) ? null : reader.GetString(reader.GetOrdinal("Descripcion"))
                    };
                }
                else
                {
                    return NotFound();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el tablero para edición.");
                return ErrorView();
            }

            ViewBag.Proyectos = await ObtenerProyectosAsync(); 
            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(BoardViewModel model)
        {
            if (!ModelState.IsValid || model.BoardId == null)
            {
                ViewBag.Proyectos = await ObtenerProyectosAsync();
                return View(model);
            }

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_BOARDS", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@Accion", 2); 
                cmd.Parameters.AddWithValue("@BoardId", model.BoardId.Value); 
                cmd.Parameters.AddWithValue("@ProjectId", model.ProjectId);
                cmd.Parameters.AddWithValue("@NombreTablero", model.NombreTablero);
                cmd.Parameters.AddWithValue("@Descripcion", string.IsNullOrWhiteSpace(model.Descripcion) ? (object)DBNull.Value : model.Descripcion);
                await conn.OpenAsync();
                await cmd.ExecuteNonQueryAsync();

                TempData["SuccessMessage"] = "Tablero actualizado correctamente.";
                return RedirectToAction("Index");
            }
            catch (SqlException ex) when (ex.Number >= 52000 && ex.Number <= 52099)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                _logger.LogWarning(ex, "Error de validación al actualizar tablero");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el tablero.");
                ModelState.AddModelError(string.Empty, "Error inesperado.");
            }

            ViewBag.Proyectos = await ObtenerProyectosAsync();
            return View(model);
        }

        private async Task<List<ProjectListViewModel>> ObtenerProyectosAsync()
        {
            var proyectos = new List<ProjectListViewModel>();

            try
            {
                var userIdClaim = User.FindFirst("UserId");
                if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                {
                    _logger.LogWarning("UserId claim no encontrado o inválido al obtener proyectos.");
                    return proyectos;
                }

                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_PROJECTS", conn);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@Accion", 3); 
                cmd.Parameters.AddWithValue("@UserId", userId); 
                cmd.Parameters.AddWithValue("@ProjectId", DBNull.Value);
                cmd.Parameters.AddWithValue("@Nombre", DBNull.Value);
                cmd.Parameters.AddWithValue("@Descripcion", DBNull.Value);

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    proyectos.Add(new ProjectListViewModel
                    {
                        ProjectId = reader.GetInt32(reader.GetOrdinal("ProjectId")),
                        Nombre = reader.GetString(reader.GetOrdinal("Nombre"))
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener lista de proyectos.");
            }

            return proyectos;
        }

        private IActionResult ErrorView()
        {
            return View("Error", new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}