using Microsoft.AspNetCore.Mvc;
using System.Data;
using Microsoft.Data.SqlClient;
using Trello.Models;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc.Rendering;
using Trello.Models.Usuario;

namespace Trello.Controllers
{
    [Authorize]
    public class UsuariosController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<UsuariosController> _logger;

        public UsuariosController(IConfiguration configuration, ILogger<UsuariosController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }
        private async Task<List<SelectListItem>> ObtenerRolesAsync()
        {
            var roles = new List<SelectListItem>();

            try
            {
                using (var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                using (var cmd = new SqlCommand("SELECT RolId, Rol FROM Tbl_Roles ORDER BY Rol", conn))
                {
                    await conn.OpenAsync();
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            roles.Add(new SelectListItem
                            {
                                Value = reader["RolId"].ToString(),
                                Text = reader["Rol"].ToString()
                            });
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Error al obtener la lista de roles");
            }

            return roles;
        }

        #region Acciones CRUD

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var roles = await ObtenerRolesAsync();
            ViewBag.Roles = roles;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserViewModel model)
        {
            var roles = await ObtenerRolesAsync();
            ViewBag.Roles = roles;

            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                if (model.RolId <= 0)
                {
                    ModelState.AddModelError(nameof(model.RolId), "Debe seleccionar un rol válido.");
                    return View(model);
                }

                using (var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                using (var cmd = new SqlCommand("USP_USERS", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Accion", 1);
                    cmd.Parameters.AddWithValue("@username", model.NombreUsuario);
                    cmd.Parameters.AddWithValue("@Email", model.Email);
                    cmd.Parameters.AddWithValue("@Contrasena", model.Contrasena);
                    cmd.Parameters.AddWithValue("@PrimerNombre", model.PrimerNombre);
                    cmd.Parameters.AddWithValue("@SegundoNombre", model.SegundoNombre ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@PrimerApellido", model.PrimerApellido);
                    cmd.Parameters.AddWithValue("@SegundoApellido", model.SegundoApellido ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@DNI", model.DNI);
                    cmd.Parameters.AddWithValue("@Sexo", model.Sexo);
                    cmd.Parameters.AddWithValue("@RolId", model.RolId);

                    await conn.OpenAsync();
                    await cmd.ExecuteNonQueryAsync();

                    TempData["SuccessMessage"] = "Usuario creado exitosamente";
                    return RedirectToAction(nameof(Listar));
                }
            }
            catch (SqlException ex) when (ex.Number >= 51000 && ex.Number <= 51099)
            {
                _logger.LogWarning(ex, "Error de validación al crear usuario");
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al crear usuario");
                ModelState.AddModelError(string.Empty, "Ocurrió un error al crear el usuario. Por favor intente nuevamente.");
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            try
            {
                var usuarios = new List<UserListViewModel>();

                using (var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                using (var cmd = new SqlCommand("USP_USERS", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Accion", 3);

                    await conn.OpenAsync();

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            usuarios.Add(new UserListViewModel
                            {
                                UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                                Username = reader.GetString(reader.GetOrdinal("username")),
                                NombreCompleto = $"{reader.GetString(reader.GetOrdinal("PrimerNombre"))} {reader.GetString(reader.GetOrdinal("PrimerApellido"))}",
                                Rol = reader.GetString(reader.GetOrdinal("Rol")) 
                            });
                        }
                    }
                }

                return View(usuarios);
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Error al listar usuarios");
                TempData["ErrorMessage"] = "Error al cargar la lista de usuarios";
                return View(new List<UserListViewModel>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> Editar(int id)
        {
            if (id <= 0)
            {
                TempData["ErrorMessage"] = "ID de usuario inválido";
                return RedirectToAction(nameof(Listar));
            }

            var roles = await ObtenerRolesAsync();
            ViewBag.Roles = roles;

            try
            {
                using (var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                using (var cmd = new SqlCommand("USP_GET_USER_BY_ID", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@UserId", id);

                    await conn.OpenAsync();

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            var model = new UserEditViewModel
                            {
                                UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                                NombreUsuario = reader.GetString(reader.GetOrdinal("username")),
                                Email = reader.GetString(reader.GetOrdinal("Email")),
                                PrimerNombre = reader.GetString(reader.GetOrdinal("PrimerNombre")),
                                SegundoNombre = reader.IsDBNull(reader.GetOrdinal("SegundoNombre")) ? null : reader.GetString(reader.GetOrdinal("SegundoNombre")),
                                PrimerApellido = reader.GetString(reader.GetOrdinal("PrimerApellido")),
                                SegundoApellido = reader.IsDBNull(reader.GetOrdinal("SegundoApellido")) ? null : reader.GetString(reader.GetOrdinal("SegundoApellido")),
                                DNI = reader.GetString(reader.GetOrdinal("DNI")),
                                Sexo = reader.GetInt32(reader.GetOrdinal("Sexo")),
                                RolId = reader.GetInt32(reader.GetOrdinal("RolId"))
                            };
                            return View(model);
                        }
                    }
                }

                TempData["ErrorMessage"] = "Usuario no encontrado";
                return RedirectToAction(nameof(Listar));
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, $"Error al cargar usuario con ID {id}");
                TempData["ErrorMessage"] = $"Error al cargar el usuario: {ex.Message}";
                return RedirectToAction(nameof(Listar));
            }

        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(int id, UserEditViewModel model)
        {
            var roles = await ObtenerRolesAsync();
            ViewBag.Roles = roles;

            if (id != model.UserId)
            {
                TempData["ErrorMessage"] = "ID de usuario no coincide";
                return RedirectToAction(nameof(Listar));
            }

            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                if (model.RolId <= 0)
                {
                    ModelState.AddModelError(nameof(model.RolId), "Debe seleccionar un rol válido.");
                    return View(model);
                }

                using (var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection")))
                using (var cmd = new SqlCommand("USP_USERS", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Accion", 2);
                    cmd.Parameters.AddWithValue("@UserId", model.UserId);
                    cmd.Parameters.AddWithValue("@username", model.NombreUsuario);
                    cmd.Parameters.AddWithValue("@Contrasena", model.Contrasena ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Email", model.Email);
                    cmd.Parameters.AddWithValue("@PrimerNombre", model.PrimerNombre);
                    cmd.Parameters.AddWithValue("@SegundoNombre", model.SegundoNombre ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@PrimerApellido", model.PrimerApellido);
                    cmd.Parameters.AddWithValue("@SegundoApellido", model.SegundoApellido ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@DNI", model.DNI);
                    cmd.Parameters.AddWithValue("@Sexo", model.Sexo);
                    cmd.Parameters.AddWithValue("@RolId", model.RolId);

                    await conn.OpenAsync();
                    await cmd.ExecuteNonQueryAsync();

                    TempData["SuccessMessage"] = "Usuario actualizado exitosamente";
                    return RedirectToAction(nameof(Listar));
                }
            }
            catch (SqlException ex) when (ex.Number >= 51000 && ex.Number <= 51099)
            {
                _logger.LogWarning(ex, "Error de validación al actualizar usuario");
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, $"Error al actualizar usuario con ID {id}");
                ModelState.AddModelError(string.Empty, "Ocurrió un error al actualizar el usuario. Por favor intente nuevamente.");
                return View(model);
            }
        }

        #endregion
    }
}
