using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TAD.API.Data;
using TAD.API.Helpers;
using TAD.API.Models;
using TAD.API.Services;

namespace TAD.API.Controllers
{
    // Software_tbl: the catalogue of firmware/software versions
    // (Documentation Center / "firmware update logs" - proposal
    // section 3.1). Engineers own this content per section 3.2
    // ("update registry and software versions").
    [Route("api/software")]
    [ApiController]
    [Authorize]
    public class SoftwareController : BaseApiController
    {
        public SoftwareController(TadDbContext db, AuditService audit) : base(db, audit)
        {
        }

        [HttpGet]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult GetAll() => Ok(Db.Software.ToList());

        [HttpPost]
        [Authorize(Roles = Roles.EngineerOrAdmin)]
        public IActionResult Create(Software software)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            Db.Software.Add(software);
            Audit.Log("Software_tbl", software.VersionNumber, "CREATE", CurrentUserId, null, software);
            Db.SaveChanges();

            return Created($"api/software/{software.VersionNumber}", software);
        }
    }

    // Software_hist_tbl: per-unit record of which firmware version was
    // installed, when, and by whom (mirrors "Kapenda's iCam-Software-
    // Version-Tracker", Figure 1 referenced in proposal section 3.1).
    [Route("api/softwarehistory")]
    [ApiController]
    [Authorize]
    public class SoftwareHistoryController : BaseApiController
    {
        public SoftwareHistoryController(TadDbContext db, AuditService audit) : base(db, audit)
        {
        }

        [HttpGet("/api/cameras/{iCamSerialNumber:int}/softwarehistory")]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult GetForCamera(int iCamSerialNumber)
        {
            var history = Db.SoftwareHistory
                .Where(h => h.ICamSerialNumber == iCamSerialNumber)
                .OrderByDescending(h => h.Date)
                .ToList();

            return Ok(history);
        }

        // ADDED: unscoped listing (most recent 500) for a software-history
        // landing page - same pattern as ServiceHistoryController.GetAll.
        [HttpGet]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult GetAll()
        {
            var history = Db.SoftwareHistory.OrderByDescending(h => h.Date).Take(500).ToList();
            return Ok(history);
        }

        [HttpPost]
        [Authorize(Roles = Roles.EngineerOrAdmin)]
        public IActionResult Create(SoftwareHistory entry)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            entry.UsrId = CurrentUserId;
            Db.SoftwareHistory.Add(entry);
            Audit.Log("Software_hist_tbl", entry.ICamSerialNumber.ToString(), "CREATE", CurrentUserId, null, entry);
            Db.SaveChanges();

            return Created($"api/softwarehistory/{entry.HistId}", entry);
        }
    }
}
