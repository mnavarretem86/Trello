using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Data;
using Trello.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace Trello.Controllers
{
    [Authorize]
    public class CardAssignmentsController : Controller
    {
        private readonly IConfiguration _config;
        private readonly ILogger<CardAssignmentsController> _logger;

        public CardAssignmentsController(IConfiguration config, ILogger<CardAssignmentsController> logger)
        {
            _config = config;
            _logger = logger;
        }

        private int? GetUserId()
        {
            var claim = User.FindFirst("UserId");
            return claim != null && int.TryParse(claim.Value, out int id) ? id : (int?)null;
        }

        [HttpGet]
        public async Task<IActionResult> ManageAssignments()
        {
            var creadorUserId = GetUserId();
            if (creadorUserId == null) return Unauthorized();

            var viewModel = new AssignmentManagementViewModel();

            try
            {
                viewModel.AvailableCards = await GetAvailableCardsAsync(creadorUserId.Value);
                viewModel.AvailableUsers = await GetAvailableUsersAsync();
                viewModel.AllAssignments = await GetAllAssignmentsAsync(creadorUserId.Value);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar datos para ManageAssignments.");
                TempData["ErrorMessage"] = "Ocurrió un error al cargar la información de asignaciones.";
            }

            return View(viewModel);
        }

        private async Task<List<CardAssignmentViewModel>> GetAllAssignmentsAsync(int creadorUserId)
        {
            var assignments = new List<CardAssignmentViewModel>();

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_CARD_ASSIGNMENTS", conn) { CommandType = CommandType.StoredProcedure };

                cmd.Parameters.AddWithValue("@Accion", 3);
                cmd.Parameters.AddWithValue("@CreadorUserId", creadorUserId);

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    assignments.Add(new CardAssignmentViewModel
                    {
                        CardAssignmentId = reader.GetInt32(reader.GetOrdinal("CardAssignmentId")),
                        CardId = reader.GetInt32(reader.GetOrdinal("CardId")),
                        CardTitle = reader.GetString(reader.GetOrdinal("CardTitle")),
                        UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                        Username = reader.GetString(reader.GetOrdinal("Username")),
                        AssignmentDate = reader.GetDateTime(reader.GetOrdinal("AssignmentDate")),
                        CreatorUserId = reader.GetInt32(reader.GetOrdinal("CreatorUserId")),
                        CreatorUsername = reader.GetString(reader.GetOrdinal("CreatorUsername")),
                        ListName = reader.GetString(reader.GetOrdinal("ListName"))
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener todas las asignaciones.");
            }

            return assignments;
        }

        private async Task<IEnumerable<SelectListItem>> GetAvailableCardsAsync(int userId)
        {
            var tarjetas = new List<SelectListItem>();

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_CARDS", conn) { CommandType = CommandType.StoredProcedure };

                cmd.Parameters.AddWithValue("@Accion", 3);
                cmd.Parameters.AddWithValue("@CardId", DBNull.Value);
                cmd.Parameters.AddWithValue("@ListId", DBNull.Value);
                cmd.Parameters.AddWithValue("@Titulo", DBNull.Value);
                cmd.Parameters.AddWithValue("@Descripcion", DBNull.Value);
                cmd.Parameters.AddWithValue("@FechaVencimiento", DBNull.Value);
                cmd.Parameters.AddWithValue("@Prioridad", DBNull.Value);
                cmd.Parameters.AddWithValue("@CreadorUserId", userId);

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    tarjetas.Add(new SelectListItem
                    {
                        Value = reader["CardId"].ToString(),
                        Text = reader["Titulo"].ToString()
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar tarjetas para el usuario {UserId}.", userId);
            }

            return tarjetas;
        }

        private async Task<IEnumerable<SelectListItem>> GetAvailableUsersAsync()
        {
            var usuarios = new List<SelectListItem>();

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_USERS", conn) { CommandType = CommandType.StoredProcedure };

                cmd.Parameters.AddWithValue("@Accion", 4);

                await conn.OpenAsync();

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    usuarios.Add(new SelectListItem
                    {
                        Value = reader["UserId"].ToString(),
                        Text = reader["username"].ToString()
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar lista de usuarios.");
            }

            return usuarios;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(AssignmentManagementViewModel viewModel)
        {
            var creadorUserId = GetUserId();
            if (creadorUserId == null) return Unauthorized();

            if (!ModelState.IsValid)
            {
                viewModel.AvailableCards = await GetAvailableCardsAsync(creadorUserId.Value);
                viewModel.AvailableUsers = await GetAvailableUsersAsync();
                viewModel.AllAssignments = await GetAllAssignmentsAsync(creadorUserId.Value);
                return View(nameof(ManageAssignments), viewModel);
            }

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_CARD_ASSIGNMENTS", conn) { CommandType = CommandType.StoredProcedure };

                cmd.Parameters.AddWithValue("@Accion", 1);
                cmd.Parameters.AddWithValue("@CardId", viewModel.NewAssignment.CardId);
                cmd.Parameters.AddWithValue("@UserId", viewModel.NewAssignment.UserId);
                cmd.Parameters.AddWithValue("@CreadorUserId", creadorUserId.Value);
                await conn.OpenAsync();

                var result = await cmd.ExecuteScalarAsync();

                if (result == null || result == DBNull.Value)
                {
                    ModelState.AddModelError("", "No se pudo asignar la tarjeta.");
                    viewModel.AvailableCards = await GetAvailableCardsAsync(creadorUserId.Value);
                    viewModel.AvailableUsers = await GetAvailableUsersAsync();
                    viewModel.AllAssignments = await GetAllAssignmentsAsync(creadorUserId.Value);
                    return View(nameof(ManageAssignments), viewModel);
                }

                TempData["SuccessMessage"] = "Usuario asignado correctamente.";
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Error SQL al asignar usuario.");
                ModelState.AddModelError(string.Empty, ex.Message);

                viewModel.AvailableCards = await GetAvailableCardsAsync(creadorUserId.Value);
                viewModel.AvailableUsers = await GetAvailableUsersAsync();
                viewModel.AllAssignments = await GetAllAssignmentsAsync(creadorUserId.Value);
                return View(nameof(ManageAssignments), viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al asignar usuario.");
                TempData["ErrorMessage"] = "Ocurrió un error al asignar el usuario. Por favor intente nuevamente.";
            }

            return RedirectToAction(nameof(ManageAssignments));
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unassign(int assignmentId)
        {
            var creadorUserId = GetUserId();
            if (creadorUserId == null) return Unauthorized();

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_CARD_ASSIGNMENTS", conn) { CommandType = CommandType.StoredProcedure };

                cmd.Parameters.AddWithValue("@Accion", 6);
                cmd.Parameters.AddWithValue("@CardAssignmentId", assignmentId);

                await conn.OpenAsync();
                await cmd.ExecuteNonQueryAsync();

                TempData["SuccessMessage"] = "Asignación eliminada correctamente.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar asignación (AssignmentId: {AssignmentId}).", assignmentId);
                TempData["ErrorMessage"] = "Ocurrió un error al eliminar la asignación.";
            }

            return RedirectToAction(nameof(ManageAssignments));
        }
    }
}
