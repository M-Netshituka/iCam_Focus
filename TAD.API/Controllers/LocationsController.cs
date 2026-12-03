using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using TAD.API.Data;
using TAD.API.Helpers;
using TAD.API.Models;
using TAD.API.Services;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace TAD.API.Controllers
{
    // Location_tbl holds the master list of deployment sites (branch,
    // region, site code - proposal section 3.1 Dashboard "Location" filter).
    // Create/Update remain Operations/Admin(proposal 3.2: "Operations
    // Managers: ... manage deployments") - unchanged from before. Delete is
    // Admin-only, matching how CamerasController.Delete is scoped, since
    // removing a site outright is destructive in the same way.
    //
    // NOTE ON UI VS API AUTHORIZATION: the wwwroot UI only shows the
    // select/edit/delete actions to Admins, per the request that added
    // them. The API itself still allows Operations to create/update a
    // location, same as before - that wasn't narrowed, since the original
    // proposal explicitly gives Operations Managers deployment management.
    // If Operations should also see the edit UI (not just Admins), or the
    // API should be tightened to match the UI exactly, that's a one-line
    // change in both places - flagged rather than silently decided either way.

    [Route("api/locations")]
    [ApiController]
    [Authorize]
    public class LocationsController : BaseApiController
    {
        public LocationsController(TadDbContext db, AuditService audit) : base(db, audit)
        {
        }

        [HttpGet]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult GetAll() => Ok(Db.Locations.ToList());

        [HttpGet("{id:int}")]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult GetById(int id)
        {
            var loc = Db.Locations.Find(id);
            return loc == null ? NotFound() : Ok(loc);
        }

        [HttpPost]
        [Authorize(Roles = Roles.OperationsOrAdmin)]
        public IActionResult Create(Location location)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            Db.Locations.Add(location);
            Audit.Log("Location_tbl", location.LocId.ToString(), "CREATE", CurrentUserId, null, location);
            Db.SaveChanges();

            return Created($"api/locations/{location.LocId}", location);
        }

        // CHANGED: converted to partial-update semantics, matching
        // CamerasController.Update - only a field the caller actually sent
        // is changed, so an edit form can submit just what changed rather
        // than the full record. Same tradeoff applies: a field can't be
        // explicitly cleared back to blank this way, only set or changed.
        [HttpPut("{id:int}")]
        [Authorize(Roles = Roles.OperationsOrAdmin)]
        public IActionResult Update(int id, Location updated)
        {
            var existing = Db.Locations.Find(id);
            if (existing == null) return NotFound();

            var before = new
            {
                existing.LocCode,
                existing.LocName,
                existing.LocDescr,
                existing.Suburb,
                existing.Region,
                existing.Direction,
                existing.SiteType,
                existing.MeasType
            };

            if (updated.LocCode != 0) existing.LocCode = updated.LocCode;
            if (updated.LocName != null) existing.LocName = updated.LocName;
            if (updated.LocDescr != null) existing.LocDescr = updated.LocDescr;
            if (updated.Suburb != null) existing.Suburb = updated.Suburb;
            if (updated.Region != null) existing.Region = updated.Region;
            if (updated.Direction != null) existing.Direction = updated.Direction;
            if (updated.SiteType != null) existing.SiteType = updated.SiteType;
            if (updated.MeasType != null) existing.MeasType = updated.MeasType;

            Audit.Log("Location_tbl", id.ToString(), "UPDATE", CurrentUserId, before, existing);
            Db.SaveChanges();

            return Ok(existing);
        }

        // ADDED: Admin-only delete. Cameras reference a location via a
        // nullable foreign key (Camera_tbl.Loc_ID), so deleting a location
        // that's still assigned to one or more cameras will fail the FK
        // constraint - caught here and turned into a clear 409 response
        // rather than a raw SQL exception (the same class of error worked
        // through earlier for camera creation).
        [HttpDelete("{id:int}")]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Delete(int id)
        {
            var existing = Db.Locations.Find(id);
            if (existing == null) return NotFound();

            try
            {
                Db.Locations.Remove(existing);
                Audit.Log("Location_tbl", id.ToString(), "DELETE", CurrentUserId, existing, null);
                Db.SaveChanges();
                return Ok();
            }
            catch (DbUpdateException)
            {
                return Conflict(new
                {
                    message = "This location is still assigned to one or more cameras and cannot be deleted. Reassign or unassign those cameras first."
                });
            }
        }
    }
}
