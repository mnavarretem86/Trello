using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Threading.Tasks;
using System.Collections.Generic; 
using System.Linq; 
using Trello.Models;

namespace Trello.Controllers
{
    [Authorize] 
    public class ProyectosController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<ProyectosController> _logger;
        public ProyectosController(IConfiguration configuration, ILogger<ProyectosController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Proyectos()
        {
            try
            {
                var userIdClaim = User.FindFirst("UserId");
                if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                {
                    _logger.LogWarning("UserId claim missing or invalid for authenticated user during project listing.");
                    return Unauthorized();
                }

                var proyectos = new List<ProjectListViewModel>();

                using (var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                using (var cmd = new SqlCommand("USP_PROJECTS", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Accion", 3); 
                    cmd.Parameters.AddWithValue("@UserId", userId);

                    cmd.Parameters.AddWithValue("@ProjectId", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Nombre", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Descripcion", DBNull.Value);

                    await conn.OpenAsync();
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            proyectos.Add(new ProjectListViewModel
                            {
                                ProjectId = reader.GetInt32(reader.GetOrdinal("ProjectId")),
                                Nombre = reader.GetString(reader.GetOrdinal("Nombre")),
                                Descripcion = reader.IsDBNull(reader.GetOrdinal("Descripcion")) ? null : reader.GetString(reader.GetOrdinal("Descripcion")),
                                FechaCreacion = reader.GetDateTime(reader.GetOrdinal("FechaCreacion"))
                            });
                        }
                    }
                }

                return View(proyectos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while loading the project list.");

                return View("Error");
            }
        }
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProjectViewModel model)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Project creation model state is invalid. Errors: {ModelStateErrors}",
                    string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
                return View(model);
            }

            try
            {
                var userIdClaim = User.FindFirst("UserId");
                if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                {
                    _logger.LogWarning("UserId claim missing or invalid during project creation. Unauthorized access attempted.");
                    ModelState.AddModelError(string.Empty, "Could not determine the current user. Please try logging in again.");
                    return Unauthorized();
                }

                int newProjectId = 0; 

                using (var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                using (var cmd = new SqlCommand("USP_PROJECTS", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@Accion", 1); 
                    cmd.Parameters.AddWithValue("@Nombre", model.Nombre ?? string.Empty); 
                    cmd.Parameters.AddWithValue("@Descripcion", string.IsNullOrWhiteSpace(model.Descripcion) ? (object)DBNull.Value : model.Descripcion);
                    cmd.Parameters.AddWithValue("@UserId", userId);


                    cmd.Parameters.AddWithValue("@ProjectId", DBNull.Value);

                    await conn.OpenAsync();

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            newProjectId = Convert.ToInt32(reader["ProjectId"]); 
                        }
                    }
                }

                TempData["SuccessMessage"] = "Project created successfully!";
                return RedirectToAction("Proyectos");

            }
            catch (SqlException ex) when (ex.Number >= 51000 && ex.Number <= 51099)
            {
                _logger.LogWarning(ex, "Validation error from database during project creation (SQL Error {SqlErrorNumber}): {ErrorMessage}", ex.Number, ex.Message);
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while creating the project.");
                ModelState.AddModelError(string.Empty, "An error occurred while creating the project. Please try again.");
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            ProjectViewModel model = null;

            try
            {
                using (var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                using (var cmd = new SqlCommand("USP_PROJECTS", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@Accion", 4); 
                    cmd.Parameters.AddWithValue("@ProjectId", id);
                    cmd.Parameters.AddWithValue("@Nombre", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Descripcion", DBNull.Value);
                    cmd.Parameters.AddWithValue("@UserId", DBNull.Value);

                    await conn.OpenAsync();

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            model = new ProjectViewModel
                            {
                                ProjectId = reader.GetInt32(reader.GetOrdinal("ProjectId")),
                                Nombre = reader.GetString(reader.GetOrdinal("Nombre")),
                                Descripcion = reader.IsDBNull(reader.GetOrdinal("Descripcion")) ? null : reader.GetString(reader.GetOrdinal("Descripcion"))
                            };
                        }
                    }
                }

                if (model == null)
                {
                    _logger.LogWarning("Project with ID {ProjectId} not found for editing.", id);
                    return NotFound();
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving project with ID {ProjectId} for editing.", id);
                return View("Error");
            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProjectViewModel model)
        {
            if (model.ProjectId == null)
            {
                ModelState.AddModelError(string.Empty, "El ProjectId es requerido para actualizar.");
                return View(model);
            }

            if (!ModelState.IsValid)
                return View(model);

            try
            {
                using (var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                using (var cmd = new SqlCommand("USP_PROJECTS", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@Accion", 2);
                    cmd.Parameters.AddWithValue("@ProjectId", model.ProjectId.Value);
                    cmd.Parameters.AddWithValue("@Nombre", model.Nombre ?? string.Empty);
                    cmd.Parameters.AddWithValue("@Descripcion", string.IsNullOrWhiteSpace(model.Descripcion) ? (object)DBNull.Value : model.Descripcion);
                    cmd.Parameters.AddWithValue("@UserId", DBNull.Value);

                    await conn.OpenAsync();
                    await cmd.ExecuteNonQueryAsync();
                }

                TempData["SuccessMessage"] = "Proyecto actualizado correctamente.";
                return RedirectToAction("Proyectos"); 
            }
            catch (SqlException ex) when (ex.Number >= 51000 && ex.Number <= 51099)
            {
                _logger.LogWarning(ex, "Error de validación al actualizar el proyecto");
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al actualizar el proyecto");
                ModelState.AddModelError(string.Empty, "Ocurrió un error al actualizar el proyecto.");
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Detalle(int id)
        {
            ProjectViewModel project = null;
            try
            {
                using (var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                using (var cmd = new SqlCommand("USP_PROJECTS", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Accion", 4); 
                    cmd.Parameters.AddWithValue("@ProjectId", id);
                    cmd.Parameters.AddWithValue("@Nombre", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Descripcion", DBNull.Value);
                    cmd.Parameters.AddWithValue("@UserId", DBNull.Value);

                    await conn.OpenAsync();
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            project = new ProjectViewModel
                            {
                                ProjectId = reader.GetInt32(reader.GetOrdinal("ProjectId")),
                                Nombre = reader.GetString(reader.GetOrdinal("Nombre")),
                                Descripcion = reader.IsDBNull(reader.GetOrdinal("Descripcion")) ? null : reader.GetString(reader.GetOrdinal("Descripcion"))
                            };
                        }
                    }
                }

                if (project == null)
                {
                    _logger.LogWarning("Project with ID {ProjectId} not found for detail view.", id);
                    return NotFound(); 
                }

                return View(project);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving details for project with ID {ProjectId}.", id);
                return View("Error");
            }
        }
    }
}