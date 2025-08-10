using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Data;
using Trello.Models;
using System.Diagnostics;

namespace Trello.Controllers
{
    [Authorize]
    public class CardsController : Controller
    {
        private readonly IConfiguration _config;
        private readonly ILogger<CardsController> _logger;

        public CardsController(IConfiguration config, ILogger<CardsController> logger)
        {
            _config = config;
            _logger = logger;
        }

        private int? GetUserId()
        {
            var claim = User.FindFirst("UserId");
            return claim != null && int.TryParse(claim.Value, out int id) ? id : (int?)null;
        }

        private async Task CargarListasAsync(int userId, int? selectedId = null)
        {
            var listas = new List<SelectListItem>();

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_GET_USER_LISTS", conn) { CommandType = CommandType.StoredProcedure };
                cmd.Parameters.AddWithValue("@UserId", userId);

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    listas.Add(new SelectListItem
                    {
                        Value = reader["ListId"].ToString(),
                        Text = reader["NombreLista"].ToString(),
                        Selected = selectedId != null && selectedId.ToString() == reader["ListId"].ToString()
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar listas para el usuario {UserId}.", userId);
            }

            ViewBag.Listas = listas;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int listId = 0)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var cards = new List<CardViewModel>();

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_CARDS", conn) { CommandType = CommandType.StoredProcedure };

                cmd.Parameters.AddWithValue("@Accion", 3); 
                cmd.Parameters.AddWithValue("@CardId", DBNull.Value);
                cmd.Parameters.AddWithValue("@ListId", listId > 0 ? (object)listId : DBNull.Value);
                cmd.Parameters.AddWithValue("@Titulo", DBNull.Value);
                cmd.Parameters.AddWithValue("@Descripcion", DBNull.Value);
                cmd.Parameters.AddWithValue("@FechaVencimiento", DBNull.Value);
                cmd.Parameters.AddWithValue("@Prioridad", DBNull.Value);
                cmd.Parameters.AddWithValue("@CreadorUserId", userId.Value);

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    cards.Add(new CardViewModel
                    {
                        CardId = reader.GetInt32(reader.GetOrdinal("CardId")),
                        ListId = reader.GetInt32(reader.GetOrdinal("ListId")),
                        ListaNombre = reader["NombreLista"]?.ToString(),
                        Titulo = reader.GetString(reader.GetOrdinal("Titulo")),
                        Descripcion = reader.IsDBNull(reader.GetOrdinal("Descripcion")) ? null : reader.GetString(reader.GetOrdinal("Descripcion")),
                        FechaVencimiento = reader.IsDBNull(reader.GetOrdinal("FechaVencimiento")) ? null : reader.GetDateTime(reader.GetOrdinal("FechaVencimiento")),
                        Prioridad = reader.IsDBNull(reader.GetOrdinal("Prioridad")) ? null : reader.GetString(reader.GetOrdinal("Prioridad")),
                        FechaCreacion = reader.GetDateTime(reader.GetOrdinal("FechaCreacion")),
                        FechaModificacion = reader.IsDBNull(reader.GetOrdinal("FechaModificacion")) ? null : reader.GetDateTime(reader.GetOrdinal("FechaModificacion")),
                        CreadorUserId = userId.Value
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener tarjetas.");
                return ErrorView();
            }

            await CargarListasAsync(userId.Value);
            return View(cards);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int listId = 0)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            await CargarListasAsync(userId.Value, listId > 0 ? listId : null);
            return View(new CardViewModel { ListId = listId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CardViewModel model)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            if (!ModelState.IsValid)
            {
                await CargarListasAsync(userId.Value, model.ListId);
                return View(model);
            }

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_CARDS", conn) { CommandType = CommandType.StoredProcedure };

                cmd.Parameters.AddWithValue("@Accion", 1); 
                cmd.Parameters.AddWithValue("@CardId", DBNull.Value);
                cmd.Parameters.AddWithValue("@ListId", model.ListId);
                cmd.Parameters.AddWithValue("@Titulo", model.Titulo);
                cmd.Parameters.AddWithValue("@Descripcion", (object)model.Descripcion ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@FechaVencimiento", (object)model.FechaVencimiento ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Prioridad", (object)model.Prioridad ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@CreadorUserId", userId.Value);

                await conn.OpenAsync();
                await cmd.ExecuteNonQueryAsync();

                TempData["SuccessMessage"] = "Tarjeta creada correctamente.";
                return RedirectToAction("Index", new { listId = model.ListId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear tarjeta.");
                ModelState.AddModelError(string.Empty, "Error al crear tarjeta: " + ex.Message);
                await CargarListasAsync(userId.Value, model.ListId);
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            CardViewModel? model = null;

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_CARDS", conn) { CommandType = CommandType.StoredProcedure };

                cmd.Parameters.AddWithValue("@Accion", 4); 
                cmd.Parameters.AddWithValue("@CardId", id);
                cmd.Parameters.AddWithValue("@ListId", DBNull.Value);
                cmd.Parameters.AddWithValue("@Titulo", DBNull.Value);
                cmd.Parameters.AddWithValue("@Descripcion", DBNull.Value);
                cmd.Parameters.AddWithValue("@FechaVencimiento", DBNull.Value);
                cmd.Parameters.AddWithValue("@Prioridad", DBNull.Value);
                cmd.Parameters.AddWithValue("@CreadorUserId", userId.Value);

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    model = new CardViewModel
                    {
                        CardId = reader.GetInt32(reader.GetOrdinal("CardId")),
                        ListId = reader.GetInt32(reader.GetOrdinal("ListId")),
                        Titulo = reader.GetString(reader.GetOrdinal("Titulo")),
                        Descripcion = reader.IsDBNull(reader.GetOrdinal("Descripcion")) ? null : reader.GetString(reader.GetOrdinal("Descripcion")),
                        FechaVencimiento = reader.IsDBNull(reader.GetOrdinal("FechaVencimiento")) ? null : reader.GetDateTime(reader.GetOrdinal("FechaVencimiento")),
                        Prioridad = reader.IsDBNull(reader.GetOrdinal("Prioridad")) ? null : reader.GetString(reader.GetOrdinal("Prioridad")),
                        FechaCreacion = reader.GetDateTime(reader.GetOrdinal("FechaCreacion")),
                        FechaModificacion = reader.IsDBNull(reader.GetOrdinal("FechaModificacion")) ? null : reader.GetDateTime(reader.GetOrdinal("FechaModificacion")),
                        CreadorUserId = userId.Value
                    };
                }
                else
                {
                    TempData["ErrorMessage"] = "Tarjeta no encontrada o sin permisos.";
                    return RedirectToAction("Index", "Lists");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al cargar la tarjeta para edición (CardId: {CardId}).", id);
                ModelState.AddModelError(string.Empty, "Error al cargar tarjeta para edición: " + ex.Message);
                return ErrorView();
            }

            await CargarListasAsync(userId.Value, model.ListId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CardViewModel model)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            if (!ModelState.IsValid || model.CardId == null)
            {
                await CargarListasAsync(userId.Value, model.ListId);
                return View(model);
            }

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_CARDS", conn) { CommandType = CommandType.StoredProcedure };

                cmd.Parameters.AddWithValue("@Accion", 2); 
                cmd.Parameters.AddWithValue("@CardId", model.CardId.Value);
                cmd.Parameters.AddWithValue("@ListId", model.ListId);
                cmd.Parameters.AddWithValue("@Titulo", model.Titulo);
                cmd.Parameters.AddWithValue("@Descripcion", (object)model.Descripcion ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@FechaVencimiento", (object)model.FechaVencimiento ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Prioridad", (object)model.Prioridad ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@CreadorUserId", userId.Value);

                await conn.OpenAsync();
                await cmd.ExecuteNonQueryAsync();

                TempData["SuccessMessage"] = "Tarjeta actualizada correctamente.";
                return RedirectToAction("Index", new { listId = model.ListId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar tarjeta (CardId: {CardId}).", model.CardId);
                ModelState.AddModelError(string.Empty, "Error al actualizar tarjeta: " + ex.Message);
                await CargarListasAsync(userId.Value, model.ListId);
            }

            return View(model);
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