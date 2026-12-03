using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TAD.API.Data;
using TAD.API.Security;
using TAD.API.Services;

namespace TAD.API.Controllers
{
    // ADDED CONTROLLER: the .NET Framework version authenticated through
    // an OWIN-provided POST /token endpoint (see the old
    // TadAuthorizationServerProvider). ASP.NET Core has no OWIN pipeline,
    // so this controller exposes the equivalent login endpoint explicitly.
    // Anyone can call this endpoint without a token (that's the point -
    // it's how a token is obtained), which is why it is explicitly marked
    // [AllowAnonymous] even though most other controllers require one.
    [Route("api/account")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private readonly TadDbContext _db;
        private readonly TokenService _tokenService;

        public AccountController(TadDbContext db, TokenService tokenService)
        {
            _db = db;
            _tokenService = tokenService;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public IActionResult Login(LoginRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = _db.Users.FirstOrDefault(u => u.Username == request.Username && u.IsActive);

            if (user == null || !PasswordHasher.Verify(request.Password, user.PasswordHash, user.PasswordSalt))
            {
                // Deliberately the same message whether the username
                // doesn't exist or the password is wrong, so a caller
                // can't use this endpoint to enumerate valid usernames.
                return Unauthorized(new { message = "The username or password is incorrect." });
            }

            var token = _tokenService.CreateToken(user);
            return Ok(new
            {
                access_token = token,
                token_type = "Bearer",
                role = user.PermissionLevel
            });
        }
    }

    // ADDED: request DTO so a raw password only ever travels through this
    // one shape, never through the User model that is persisted/returned
    // elsewhere (User exposes PasswordHash/Salt, never a plaintext field).
    public class LoginRequest
    {
        [Required]
        public string Username { get; set; }

        [Required]
        public string Password { get; set; }
    }
}
