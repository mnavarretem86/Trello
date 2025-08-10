using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Data;
using System.Diagnostics;
using Trello.Models;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc.Rendering; 

namespace Trello.Controllers
{
    [Authorize]
    public class ListsController : Controller
    {
        private readonly IConfiguration _config;
        private readonly ILogger<ListsController> _logger;

        public ListsController(IConfiguration config, ILogger<ListsController> logger)
        {
            _config = config;
            _logger = logger;
        }

        private int? GetUserId()
        {
            var claim = User.FindFirst("UserId");
            return claim != null && int.TryParse(claim.Value, out int id) ? id : (int?)null;
        }

        private async Task<List<BoardViewModel>> GetUserBoardsAsync(int userId)
        {
            var userBoards = new List<BoardViewModel>();
            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_BOARDS", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };
                cmd.Parameters.AddWithValue("@Accion", 3);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@BoardId", DBNull.Value);
                cmd.Parameters.AddWithValue("@NombreTablero", DBNull.Value);
                cmd.Parameters.AddWithValue("@ProjectId", DBNull.Value);
                cmd.Parameters.AddWithValue("@Descripcion", DBNull.Value);

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    userBoards.Add(new BoardViewModel
                    {
                        BoardId = reader.GetInt32(reader.GetOrdinal("BoardId")),
                        NombreTablero = reader.GetString(reader.GetOrdinal("NombreTablero"))
                    });
                }
                _logger.LogInformation("GetUserBoardsAsync: Se encontraron {Count} tableros para el UserId {UserId}.", userBoards.Count, userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en GetUserBoardsAsync al obtener los tableros del usuario {UserId}.", userId);
                return new List<BoardViewModel>();
            }
            return userBoards;
        }


        [HttpGet]
        public async Task<IActionResult> Index(int? boardId)
        {
            var userId = GetUserId();
            if (userId == null)
            {
                _logger.LogWarning("ListsController.Index: UserId no encontrado o inválido. Usuario no autorizado.");
                return Unauthorized();
            }

            var model = new ListsIndexViewModel();
            model.UserBoards = await GetUserBoardsAsync(userId.Value);
            ViewBag.BoardSelectList = new SelectList(model.UserBoards, "BoardId", "NombreTablero", boardId);

            _logger.LogInformation("ListsController.Index: Loaded {BoardCount} user boards. Selected boardId: {BoardId}", model.UserBoards.Count, boardId);
            if (boardId.HasValue && boardId.Value > 0)
            {
                model.SelectedBoardId = boardId.Value;
                model.SelectedBoardName = model.UserBoards.FirstOrDefault(b => b.BoardId == boardId.Value)?.NombreTablero;
                _logger.LogInformation("ListsController.Index: boardId {BoardId} seleccionado. Intentando cargar listas.", boardId.Value);

                try
                {
                    using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                    using var cmd = new SqlCommand("USP_LISTS", conn)
                    {
                        CommandType = CommandType.StoredProcedure
                    };

                    cmd.Parameters.AddWithValue("@Accion", 3);
                    cmd.Parameters.AddWithValue("@BoardId", boardId.Value);
                    cmd.Parameters.AddWithValue("@UserId", userId.Value);
                    cmd.Parameters.AddWithValue("@ListId", DBNull.Value);
                    cmd.Parameters.AddWithValue("@NombreLista", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Orden", DBNull.Value);

                    await conn.OpenAsync();
                    _logger.LogDebug("ListsController.Index: Conexión abierta para USP_LISTS. Ejecutando reader.");

                    using var reader = await cmd.ExecuteReaderAsync();
                    if (reader.HasRows)
                    {
                        var schemaTable = reader.GetSchemaTable();
                        if (schemaTable != null)
                        {
                            var columnNames = string.Join(", ", schemaTable.Rows.Cast<DataRow>().Select(r => r["ColumnName"].ToString()));
                            _logger.LogDebug("ListsController.Index: Columnas devueltas por USP_LISTS: {ColumnNames}", columnNames);
                        }
                    }


                    model.BoardLists = new List<ListViewModel>(); 

                    while (await reader.ReadAsync())
                    {
                        try
                        {
                            model.BoardLists.Add(new ListViewModel
                            {
                                ListId = reader.GetInt32(reader.GetOrdinal("ListId")),
                                BoardId = reader.GetInt32(reader.GetOrdinal("BoardId")),
                                NombreTablero = reader.GetString(reader.GetOrdinal("NombreTablero")),
                                NombreLista = reader.GetString(reader.GetOrdinal("NombreLista")),
                                Orden = reader.GetInt32(reader.GetOrdinal("Orden")),
                                FechaCreacion = reader.GetDateTime(reader.GetOrdinal("FechaCreacion")),
                                FechaModificacion = reader.GetDateTime(reader.GetOrdinal("FechaModificacion"))
                            });
                        }
                        catch (Exception innerEx)
                        {
                            _logger.LogError(innerEx, "Error al mapear una fila de lista en ListsController.Index para BoardId {BoardId}. Fila actual (intenta obtener datos si es posible): ListId={ListId}, NombreLista={NombreLista}",
                                boardId.Value,
                                reader.GetOrdinal("ListId") != -1 && !reader.IsDBNull(reader.GetOrdinal("ListId")) ? reader.GetInt32(reader.GetOrdinal("ListId")).ToString() : "N/A",
                                reader.GetOrdinal("NombreLista") != -1 && !reader.IsDBNull(reader.GetOrdinal("NombreLista")) ? reader.GetString(reader.GetOrdinal("NombreLista")) : "N/A"
                            );

                        }
                    }
                    _logger.LogInformation("ListsController.Index: Se encontraron {ListCount} listas para el BoardId {BoardId}.", model.BoardLists.Count, boardId.Value);
                }
                catch (SqlException ex) when (ex.Number >= 53000 && ex.Number <= 53099)
                {
                    ModelState.AddModelError(string.Empty, $"Error de base de datos: {ex.Message}");
                    _logger.LogWarning(ex, "ListsController.Index: Error de validación o permisos al listar listas para BoardId {BoardId}.", boardId.Value);
                    model.BoardLists = new List<ListViewModel>();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "ListsController.Index: Error inesperado al listar listas para BoardId {BoardId}.", boardId.Value);
                    model.BoardLists = new List<ListViewModel>(); 
                    return ErrorView();
                }
            }
            else
            {
                model.BoardLists = new List<ListViewModel>(); 
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Create(int boardId)
        {
            if (boardId <= 0)
            {
                TempData["ErrorMessage"] = "Debe seleccionar un tablero para crear una lista.";
                return RedirectToAction("Index");
            }
            return View(new ListViewModel { BoardId = boardId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ListViewModel model)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            if (!ModelState.IsValid || model.BoardId <= 0)
            {
                ModelState.AddModelError("BoardId", "El ID del tablero es inválido.");
                return View(model);
            }

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_LISTS", conn) { CommandType = CommandType.StoredProcedure };

                cmd.Parameters.AddWithValue("@Accion", 1);
                cmd.Parameters.AddWithValue("@BoardId", model.BoardId);
                cmd.Parameters.AddWithValue("@NombreLista", model.NombreLista);
                cmd.Parameters.AddWithValue("@Orden", model.Orden);
                cmd.Parameters.AddWithValue("@ListId", DBNull.Value);
                cmd.Parameters.AddWithValue("@UserId", userId);

                await conn.OpenAsync();
                await cmd.ExecuteNonQueryAsync();

                TempData["SuccessMessage"] = "Lista creada correctamente.";
                return RedirectToAction("Index", new { boardId = model.BoardId });
            }
            catch (SqlException ex) when (ex.Number >= 53000 && ex.Number <= 53099)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                _logger.LogWarning(ex, "Error de validación al crear lista.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear la lista.");
                ModelState.AddModelError(string.Empty, "Error inesperado.");
            }
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            ListViewModel? model = null;

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_LISTS", conn) { CommandType = CommandType.StoredProcedure };

                cmd.Parameters.AddWithValue("@Accion", 4);
                cmd.Parameters.AddWithValue("@ListId", id);
                cmd.Parameters.AddWithValue("@BoardId", DBNull.Value); 
                cmd.Parameters.AddWithValue("@NombreLista", DBNull.Value);
                cmd.Parameters.AddWithValue("@Orden", DBNull.Value);
                cmd.Parameters.AddWithValue("@UserId", userId); 

                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    model = new ListViewModel
                    {
                        ListId = id,
                        BoardId = reader.GetInt32(reader.GetOrdinal("BoardId")),
                        NombreTablero = reader.GetString(reader.GetOrdinal("NombreTablero")),
                        NombreLista = reader.GetString(reader.GetOrdinal("NombreLista")),
                        Orden = reader.GetInt32(reader.GetOrdinal("Orden")),
                        FechaCreacion = reader.GetDateTime(reader.GetOrdinal("FechaCreacion")),
                        FechaModificacion = reader.GetDateTime(reader.GetOrdinal("FechaModificacion"))
                    };
                }
                else
                {
                    TempData["ErrorMessage"] = "Lista no encontrada o no tiene permisos para verla.";
                    return RedirectToAction("Index");
                }
            }
            catch (SqlException ex) when (ex.Number >= 53000 && ex.Number <= 53099)
            {
                TempData["ErrorMessage"] = $"Error de base de datos: {ex.Message}";
                _logger.LogWarning(ex, "Error de validación o permisos al obtener lista para edición.");
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener la lista para edición.");
                return ErrorView();
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ListViewModel model)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            if (!ModelState.IsValid || model.ListId == null || model.BoardId <= 0)
            {
                ModelState.AddModelError(string.Empty, "Datos de lista inválidos.");
                return View(model);
            }

            try
            {
                using var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection"));
                using var cmd = new SqlCommand("USP_LISTS", conn) { CommandType = CommandType.StoredProcedure };

                cmd.Parameters.AddWithValue("@Accion", 2);
                cmd.Parameters.AddWithValue("@ListId", model.ListId);
                cmd.Parameters.AddWithValue("@BoardId", model.BoardId); 
                cmd.Parameters.AddWithValue("@NombreLista", model.NombreLista);
                cmd.Parameters.AddWithValue("@Orden", model.Orden);
                cmd.Parameters.AddWithValue("@UserId", userId);

                await conn.OpenAsync();
                await cmd.ExecuteNonQueryAsync();

                TempData["SuccessMessage"] = "Lista actualizada correctamente.";
                return RedirectToAction("Index", new { boardId = model.BoardId });
            }
            catch (SqlException ex) when (ex.Number >= 53000 && ex.Number <= 53099)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                _logger.LogWarning(ex, "Error de validación al actualizar lista.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar la lista.");
                ModelState.AddModelError(string.Empty, "Error inesperado.");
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