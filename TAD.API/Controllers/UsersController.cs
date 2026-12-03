using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TAD.API.Data;
using TAD.API.Helpers;
using TAD.API.Models;
using TAD.API.Security;
using TAD.API.Services;

namespace TAD.API.Controllers
{
    // Implements "Admin Panel: User and role management" (proposal
    // section 3.1). Restricted entirely to Admin, per section 3.2
    // ("IT/Admin: ... user management, and full platform access") - no
    // other role is described as managing accounts.
    [Route("api/users")]
    [ApiController]
    [Authorize(Roles = Roles.Admin)]
    public class UsersController : BaseApiController
    {
        public UsersController(TadDbContext db, AuditService audit) : base(db, audit)
        {
        }

        [HttpGet]
        public IActionResult GetAll()
        {
            // Password hash/salt are never returned to any client.
            var users = Db.Users.Select(u => new
            {
                u.UsrId, u.Username, u.Name, u.Surname, u.TmtEmail,
                u.Department, u.Location, u.PermissionLevel, u.IsActive, u.CreatedDate
            }).ToList();

            return Ok(users);
        }

        [HttpPost]
        public IActionResult Create(NewUserRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (Db.Users.Any(u => u.Username == request.Username))
                return BadRequest("Username already exists.");

            PasswordHasher.CreateHash(request.Password, out var hash, out var salt);

            var user = new User
            {
                Username = request.Username,
                PasswordHash = hash,
                PasswordSalt = salt,
                Name = request.Name,
                Surname = request.Surname,
                TmtEmail = request.TmtEmail,
                Department = request.Department,
                Location = request.Location,
                PermissionLevel = request.PermissionLevel
            };

            Db.Users.Add(user);
            Audit.Log("User_tbl", user.Username, "CREATE", CurrentUserId, null, new { user.Username, user.PermissionLevel });
            Db.SaveChanges();

            return Created($"api/users/{user.UsrId}", new { user.UsrId, user.Username });
        }

        [HttpPut("{id:int}/deactivate")]
        public IActionResult Deactivate(int id)
        {
            var user = Db.Users.Find(id);
            if (user == null) return NotFound();

            // Soft-disable rather than delete, so historical records
            // (Usr_ID foreign keys across every log table) stay valid.
            user.IsActive = false;
            Audit.Log("User_tbl", id.ToString(), "UPDATE", CurrentUserId, new { WasActive = true }, new { IsActive = false });
            Db.SaveChanges();

            return Ok();
        }
    }

    // DTO so raw passwords never travel through the same model that is
    // persisted/returned elsewhere (User model exposes hash/salt, never a
    // plaintext password field).
    public class NewUserRequest
    {
        [Required]
        public string Username { get; set; }

        [Required, MinLength(8)]
        public string Password { get; set; }

        [Required]
        public string Name { get; set; }

        [Required]
        public string Surname { get; set; }

        [Required]
        public string TmtEmail { get; set; }

        public string Department { get; set; }
        public string Location { get; set; }

        [Required]
        public string PermissionLevel { get; set; }
    }
}
