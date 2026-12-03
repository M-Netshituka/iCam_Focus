using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TAD.API.Data;
using TAD.API.Helpers;
using TAD.API.Models;
using TAD.API.Services;

namespace TAD.API.Controllers
{
    // Implements "Engineering Logs" (proposal section 3.1): maintenance
    // reports, configuration changes, repair history, technician notes.
    // Write access is Engineer/Admin only, per section 3.2
    // ("Engineers/Technicians: ... maintain engineering logs").
    [Route("api/servicehistory")]
    [ApiController]
    [Authorize]
    public class ServiceHistoryController : BaseApiController
    {
        public ServiceHistoryController(TadDbContext db, AuditService audit) : base(db, audit)
        {
        }

        [HttpGet("/api/cameras/{iCamSerialNumber:int}/servicehistory")]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult GetForCamera(int iCamSerialNumber)
        {
            var history = Db.ServiceHistory
                .Where(h => h.ICamSerialNumber == iCamSerialNumber)
                .OrderByDescending(h => h.Date)
                .ToList();

            return Ok(history);
        }

        // ADDED: unscoped listing (most recent 500, across every camera)
        // for the Engineering Logs landing page. GetForCamera above still
        // covers "history for one specific camera"; this covers "what's
        // been logged recently across the fleet."
        [HttpGet]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult GetAll()
        {
            var history = Db.ServiceHistory.OrderByDescending(h => h.Date).Take(500).ToList();
            return Ok(history);
        }

        [HttpPost]
        [Authorize(Roles = Roles.EngineerOrAdmin)]
        public IActionResult Create(ServiceHistory entry)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            entry.UsrId = CurrentUserId;
            Db.ServiceHistory.Add(entry);
            Audit.Log("Service_hist_tbl", entry.ICamSerialNumber.ToString(), "CREATE", CurrentUserId, null, entry);
            Db.SaveChanges();

            return Created($"api/servicehistory/{entry.HistId}", entry);
        }
    }
}
