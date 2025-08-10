using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using Trello.Models;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Threading.Tasks;

namespace Trello.Controllers
{
    public class AuthController : Controller
    {
        private readonly IConfiguration _configuration;

        public AuthController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }


        [HttpPost]
        public async Task<IActionResult> Login(UserLoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
            using var cmd = new SqlCommand("USP_ValidarUsuario", conn);
            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("@Username", model.Username);
            cmd.Parameters.AddWithValue("@Contrasena", model.Password);

            await conn.OpenAsync();

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var authResult = new UserAuthResult
                {
                    UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                    RolId = reader.GetInt32(reader.GetOrdinal("RolId")),
                    Username = reader.GetString(reader.GetOrdinal("Username")),
                    PrimerNombre = reader.GetString(reader.GetOrdinal("PrimerNombre"))
                };

                var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, authResult.UserId.ToString()),
            new Claim(ClaimTypes.Name, authResult.Username),
            new Claim("PrimerNombre", authResult.PrimerNombre),
            new Claim("UserId", authResult.UserId.ToString()),
            new Claim("RolId", authResult.RolId.ToString())
        };

                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30)
                };

                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);
                HttpContext.Session.SetInt32("UserId", authResult.UserId);
                HttpContext.Session.SetInt32("RolId", authResult.RolId);
                HttpContext.Session.SetString("Username", authResult.Username);
                HttpContext.Session.SetString("PrimerNombre", authResult.PrimerNombre);

                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(string.Empty, "Credenciales incorrectas.");
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
