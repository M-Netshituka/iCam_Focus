using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using TAD.API.Data;
using TAD.API.Helpers;
using TAD.API.Models;
using TAD.API.Services;

namespace TAD.API.Controllers
{
    // Implements "iCam Registry" (proposal section 3.1): master list of all
    // iCam devices with searchable/filterable metadata, expandable to show
    // component serials and calibration certificates.
    //
    // Role reasoning (proposal section 3.2) - unchanged from the Framework
    // version:
    //  - GET: every authenticated role needs to see device status/metadata.
    //  - POST/PUT: Engineers register new units and keep the registry
    //    current; Operations Managers may edit calibration data; Admin has
    //    full access. Enforcement Officers are read-only here (they log
    //    incidents and site-code changes via LocationHistoryController).
    //  - DELETE: Admin only - removing a registry entry is destructive and
    //    is not one of the actions any other role is described as needing.
    [Route("api/cameras")]
    [ApiController]
    [Authorize]
    public class CamerasController : BaseApiController
    {
        public CamerasController(TadDbContext db, AuditService audit) : base(db, audit)
        {
        }

        // CHANGED: now eager-loads Location via .Include(), so the
        // response carries the site's name/code/etc. alongside each
        // camera instead of just its bare LocId. Needed for the dashboard,
        // which must show a camera's location, not just its numeric id.
        // Safe to do without hitting the earlier circular-reference issue:
        // Location has no navigation property back to Camera (see the
        // chat discussion on this), so there's no loop to worry about.
        [HttpGet]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult GetAll(string status = null, string siteType = null)
        {
            var query = Db.Cameras.Include(c => c.Location).AsQueryable();

            // Basic filtering support for the Dashboard view (proposal
            // section 3.1: "Status - active, offline, under maintenance").
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(c => c.Status == status);
            if (!string.IsNullOrWhiteSpace(siteType))
                query = query.Where(c => c.Location.SiteType == siteType);

            return Ok(query.ToList());
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult GetById(int id)
        {
            var camera = Db.Cameras.Include(c => c.Location).FirstOrDefault(c => c.ICamSerialNumber == id);
            if (camera == null) return NotFound();
            return Ok(camera);
        }

        // FIXED (found during testing): this used to take a Camera directly
        // as the request body. Camera has navigation properties
        // (SerialComponents -> ICamSerialComponents -> Camera, and Location)
        // that reference back to each other. Swagger cannot generate a
        // sensible example for that loop, and the resulting example JSON
        // failed to deserialize with "The JSON value could not be converted
        // to TAD.API.Models.Camera" at $.serialComponents.camera. Taking a
        // plain CameraRequest DTO here - with no navigation properties at
        // all - removes the loop from the request shape entirely, and is
        // also generally good practice: API input should never bind
        // directly to an EF entity, since a client could otherwise set
        // fields it has no business setting.
        [HttpPost]
        [Authorize(Roles = Roles.EngineerOrAdmin)]
        public IActionResult Create(CameraRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var camera = new Camera
            {
                ICamSerialNumber = request.ICamSerialNumber,
                ICamType = request.ICamType,
                HardwareId = request.HardwareId,
                ModelNumber = request.ModelNumber,
                Status = request.Status,
                DeploymentDate = request.DeploymentDate,
                CalDateLast = request.CalDateLast,
                CalDateNext = request.CalDateNext,
                SysVer = request.SysVer,
                Owner = request.Owner,
                CalCertLink = request.CalCertLink,
                LocId = request.LocId
            };

            Db.Cameras.Add(camera);
            Audit.Log("Camera_tbl", camera.ICamSerialNumber.ToString(), "CREATE", CurrentUserId, null, camera);

            // ADDED: every camera now automatically gets one connectivity record at
            // creation time, using whatever IP fields were supplied (null is fine -
            // see ComponentsRequest/CameraRequest for the same "blank is allowed"
            // pattern elsewhere). Both inserts commit together in the SaveChanges()
            // call below, so the camera never ends up without a connectivity row.
            var connectivity = new Connectivity
            {
                ICamSerialNumber = camera.ICamSerialNumber,
                WiFiIp = request.WiFiIp,
                EthernetIp = request.EthernetIp,
                LanIp = request.LanIp,
                ThreeGIp = request.ThreeGIp,
                Trigger = "Initial setup (camera created)"
            };
            Db.Connectivity.Add(connectivity);
            Audit.Log("Connectivity_tbl", camera.ICamSerialNumber.ToString(), "CREATE", CurrentUserId, null, connectivity);

            Db.SaveChanges();

            return Created($"api/cameras/{camera.ICamSerialNumber}", camera);
        }

        // CHANGED: was a full overwrite (every field replaced, even ones
        // left out of the request, which would wipe them to null/blank).
        // Now a partial update - a field is only changed if the caller
        // actually included a value for it. Leaving a field out (or
        // sending it as null) keeps whatever was already stored, so a
        // client can update just e.g. Status without having to re-send
        // every other field on the camera.
        //
        // Tradeoff: because "left out" and "explicitly cleared" look
        // identical in JSON, this means there is currently no way to
        // reset a field back to blank/null through this endpoint (e.g.
        // unassigning LocId). If that's ever needed, it should be its own
        // small dedicated action rather than overloading this one.
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Engineer,Operations,Admin")]
        public IActionResult Update(int id, CameraRequest updated)
        {
            var existing = Db.Cameras.Find(id);
            if (existing == null) return NotFound();

            var before = new
            {
                existing.ICamType, existing.HardwareId, existing.ModelNumber, existing.Status,
                existing.DeploymentDate, existing.CalDateLast, existing.CalDateNext, existing.SysVer,
                existing.Owner, existing.CalCertLink, existing.LocId
            };

            if (updated.ICamType != null) existing.ICamType = updated.ICamType;
            if (updated.HardwareId != null) existing.HardwareId = updated.HardwareId;
            if (updated.ModelNumber != null) existing.ModelNumber = updated.ModelNumber;
            if (updated.Status != null) existing.Status = updated.Status;
            if (updated.DeploymentDate.HasValue) existing.DeploymentDate = updated.DeploymentDate;
            if (updated.CalDateLast.HasValue) existing.CalDateLast = updated.CalDateLast;
            if (updated.CalDateNext.HasValue) existing.CalDateNext = updated.CalDateNext;
            if (updated.SysVer.HasValue) existing.SysVer = updated.SysVer;
            if (updated.Owner != null) existing.Owner = updated.Owner;
            if (updated.CalCertLink != null) existing.CalCertLink = updated.CalCertLink;
            if (updated.LocId.HasValue) existing.LocId = updated.LocId;

            Audit.Log("Camera_tbl", id.ToString(), "UPDATE", CurrentUserId, before, existing);
            Db.SaveChanges();

            return Ok(existing);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Delete(int id)
        {
            var existing = Db.Cameras.Find(id);
            if (existing == null) return NotFound();

            Db.Cameras.Remove(existing);
            Audit.Log("Camera_tbl", id.ToString(), "DELETE", CurrentUserId, existing, null);
            Db.SaveChanges();

            return Ok();
        }
    }

    // ADDED: request DTO for Create/Update - see the comment on Create()
    // above for why this exists instead of binding to Camera directly.
    // ICamSerialNumber is included because it is the (client-supplied,
    // non-identity) primary key - required on Create, ignored on Update
    // since the {id} route segment is authoritative there.
    public class CameraRequest
    {
        public int ICamSerialNumber { get; set; }

        [Required, MaxLength(20)]
        public string ICamType { get; set; }

        [MaxLength(50)]
        public string HardwareId { get; set; }

        [MaxLength(50)]
        public string ModelNumber { get; set; }

        [MaxLength(20)]
        public string Status { get; set; }

        public DateTime? DeploymentDate { get; set; }
        public DateTime? CalDateLast { get; set; }
        public DateTime? CalDateNext { get; set; }
        public int? SysVer { get; set; }

        [MaxLength(100)]
        public string Owner { get; set; }

        [MaxLength(255)]
        public string CalCertLink { get; set; }

        public int? LocId { get; set; }

        public string WiFiIp { get; set; }

        public string EthernetIp { get; set; }

        public string LanIp { get; set; }
        public string ThreeGIp { get; set; }

    }
}
