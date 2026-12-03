using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TAD.API.Data;
using TAD.API.Helpers;
using TAD.API.Models;
using TAD.API.Services;

namespace TAD.API.Controllers
{
    // Location_hist_tbl: a running log of where an iCam unit has been
    // deployed. Write access includes Enforcement, since proposal
    // section 3.2 specifically gives Enforcement Officers the ability to
    // "change site codes" - everything else (Operations/Engineer/Admin)
    // may also log a move as part of managing deployments.
    [Route("api/locationhistory")]
    [ApiController]
    [Authorize]
    public class LocationHistoryController : BaseApiController
    {
        public LocationHistoryController(TadDbContext db, AuditService audit) : base(db, audit)
        {
        }

        // CHANGED FOR .NET CORE: a route template starting with "/" is an
        // absolute, app-rooted route in ASP.NET Core attribute routing -
        // the direct equivalent of the "~/" prefix Web API 2 used for the
        // same purpose (overriding the controller's own [Route] prefix).
        [HttpGet("/api/cameras/{iCamSerialNumber:int}/locationhistory")]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult GetForCamera(int iCamSerialNumber)
        {
            var history = Db.LocationHistory
                .Where(h => h.ICamSerialNumber == iCamSerialNumber)
                .OrderByDescending(h => h.Date)
                .ToList();

            return Ok(history);
        }

        // ADDED: unscoped listing (most recent 500), for symmetry with the
        // other history controllers. Not currently given its own nav page
        // in wwwroot - see the Word doc for scoping notes on this round of
        // UI additions.
        [HttpGet]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult GetAll()
        {
            var history = Db.LocationHistory.OrderByDescending(h => h.Date).Take(500).ToList();
            return Ok(history);
        }

        [HttpPost]
        [Authorize(Roles = "Enforcement,Operations,Engineer,Admin")]
        public IActionResult Create(LocationHistory entry)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            entry.UsrId = CurrentUserId; // always trust the token, never a client-supplied user id
            Db.LocationHistory.Add(entry);
            Audit.Log("Location_hist_tbl", entry.ICamSerialNumber.ToString(), "CREATE", CurrentUserId, null, entry);
            Db.SaveChanges();

            return Created($"api/locationhistory/{entry.HistId}", entry);
        }
    }
}
