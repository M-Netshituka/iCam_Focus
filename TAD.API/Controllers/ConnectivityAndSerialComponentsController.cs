using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using TAD.API.Data;
using TAD.API.Helpers;
using TAD.API.Models;
using TAD.API.Services;

namespace TAD.API.Controllers
{
    // Connectivity_tbl: network configuration history (WiFi/Ethernet/
    // LAN/3G IPs - proposal section 4.1 "IP Addresses"). Engineers/Admin
    // own network configuration as part of maintaining the units.
    [Route("api/connectivity")]
    [ApiController]
    [Authorize]
    public class ConnectivityController : BaseApiController
    {
        public ConnectivityController(TadDbContext db, AuditService audit) : base(db, audit)
        {
        }

        [HttpGet("/api/cameras/{iCamSerialNumber:int}/connectivity")]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult GetForCamera(int iCamSerialNumber)
        {
            var history = Db.Connectivity
                .Where(c => c.ICamSerialNumber == iCamSerialNumber)
                .OrderByDescending(c => c.Date)
                .ToList();

            return Ok(history);
        }
        
        // ADDED: unscoped listing (most recent 500) for the Connectivity
        // landing page - same pattern as ServiceHistoryController.GetAll.
        [HttpGet]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult GetAll()
        {
            var history = Db.Connectivity.OrderByDescending(c => c.Date).Take(500).ToList();
            return Ok(history);
        }

        [HttpPost]
        [Authorize(Roles = Roles.EngineerOrAdmin)]
        public IActionResult Create(Connectivity entry)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            Db.Connectivity.Add(entry);
            Audit.Log("Connectivity_tbl", entry.ICamSerialNumber.ToString(), "CREATE", CurrentUserId, null, entry);
            Db.SaveChanges();

            return Created($"api/connectivity/{entry.ConnId}", entry);
        }

        // ADDED: the Connectivity page now edits a camera's connectivity record
        // in place rather than appending a new history row each time - "date of
        // last change" per the requirement, not a log entry timestamp. Mirrors
        // ICamSerialComponentsController.Upsert's create-if-missing pattern,
        // since a camera created before this feature existed won't have a row
        // yet the first time someone edits it here.
        [HttpPut("/api/cameras/{iCamSerialNumber:int}/connectivity")]
        [Authorize(Roles = Roles.EngineerOrAdmin)]
        public IActionResult Upsert(int iCamSerialNumber, ConnectivityRequest request)
        {
            var existing = Db.Connectivity
                .Where(c => c.ICamSerialNumber == iCamSerialNumber)
                .OrderByDescending(c => c.Date)
                .FirstOrDefault();

            if (existing == null)
            {
                var created = new Connectivity
                {
                    ICamSerialNumber = iCamSerialNumber,
                    WiFiIp = request.WiFiIp,
                    EthernetIp = request.EthernetIp,
                    LanIp = request.LanIp,
                    ThreeGIp = request.ThreeGIp,
                    Trigger = request.Trigger
                };
                Db.Connectivity.Add(created);
                Audit.Log("Connectivity_tbl", iCamSerialNumber.ToString(), "CREATE", CurrentUserId, null, created);
                Db.SaveChanges();
                return Ok(created);
            }

            var before = new { existing.WiFiIp, existing.EthernetIp, existing.LanIp, existing.ThreeGIp, existing.Trigger };
            if (request.WiFiIp != null) existing.WiFiIp = request.WiFiIp;
            if (request.EthernetIp != null) existing.EthernetIp = request.EthernetIp;
            if (request.LanIp != null) existing.LanIp = request.LanIp;
            if (request.ThreeGIp != null) existing.ThreeGIp = request.ThreeGIp;
            if (request.Trigger != null) existing.Trigger = request.Trigger;
            existing.Date = DateTime.UtcNow; // "date of last change"

            Audit.Log("Connectivity_tbl", iCamSerialNumber.ToString(), "UPDATE", CurrentUserId, before, existing);
            Db.SaveChanges();
            return Ok(existing);
        }
    }

    // iCam_serial_tbl: component-level serial numbers (Carrier/SOM/PSU/
    // RFID/Camera/SMD - proposal section 3.1 "Entries expandable to
    // display associated component serial numbers"). One row per Camera,
    // so Create/Update rather than an open-ended log.
    [Route("api/cameras")]
    [ApiController]
    [Authorize]
    public class ICamSerialComponentsController : BaseApiController
    {
        public ICamSerialComponentsController(TadDbContext db, AuditService audit) : base(db, audit)
        {
        }

        [HttpGet("{iCamSerialNumber:int}/components")]
        [Authorize(Roles = Roles.AnyAuthenticated)]
        public IActionResult Get(int iCamSerialNumber)
        {
            var components = Db.ICamSerialComponents.Find(iCamSerialNumber);
            return components == null ? NotFound() : Ok(components);
        }

        // FIXED (same bug as CamerasController.Create - see that file's
        // comment for the full explanation): ICamSerialComponents has a
        // Camera navigation property that points back to a Camera whose
        // own SerialComponents property points back here, so binding
        // straight to ICamSerialComponents hits the same Swagger/
        // deserialization problem. IComponentsRequest below has no
        // navigation properties, so there is no loop to trip over.
        // CHANGED: the update branch (an existing components row) used to
        // fully overwrite all six serial fields, even ones left out of the
        // request. It now only changes a field if the caller actually sent
        // a value for it - same reasoning and the same tradeoff as
        // CamerasController.Update (see that comment): there is no way to
        // clear a serial field back to blank through this endpoint, only
        // to set or change one. The create branch (no existing row yet)
        // is unaffected - there's nothing to accidentally overwrite there.
        [HttpPut("{iCamSerialNumber:int}/components")]
        [Authorize(Roles = Roles.EngineerOrAdmin)]
        public IActionResult Upsert(int iCamSerialNumber, ComponentsRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var existing = Db.ICamSerialComponents.Find(iCamSerialNumber);
            if (existing == null)
            {
                var created = new ICamSerialComponents
                {
                    ICamSerialNumber = iCamSerialNumber,
                    CarrierSrl = request.CarrierSrl,
                    SomSrl = request.SomSrl,
                    PsuSrl = request.PsuSrl,
                    RfidSrl = request.RfidSrl,
                    CameraSrl = request.CameraSrl,
                    SmdSrl = request.SmdSrl
                };
                Db.ICamSerialComponents.Add(created);
                Audit.Log("iCam_serial_tbl", iCamSerialNumber.ToString(), "CREATE", CurrentUserId, null, created);
                Db.SaveChanges();
                return Ok(created);
            }

            var before = new { existing.CarrierSrl, existing.SomSrl, existing.PsuSrl, existing.RfidSrl, existing.CameraSrl, existing.SmdSrl };
            if (request.CarrierSrl != null) existing.CarrierSrl = request.CarrierSrl;
            if (request.SomSrl != null) existing.SomSrl = request.SomSrl;
            if (request.PsuSrl != null) existing.PsuSrl = request.PsuSrl;
            if (request.RfidSrl != null) existing.RfidSrl = request.RfidSrl;
            if (request.CameraSrl != null) existing.CameraSrl = request.CameraSrl;
            if (request.SmdSrl != null) existing.SmdSrl = request.SmdSrl;
            Audit.Log("iCam_serial_tbl", iCamSerialNumber.ToString(), "UPDATE", CurrentUserId, before, existing);

            Db.SaveChanges();
            return Ok(existing);
        }
    }

    // ADDED: request DTO for Upsert - see the comment above for why this
    // exists instead of binding to ICamSerialComponents directly.
    public class ComponentsRequest
    {
        public string CarrierSrl { get; set; }
        public string SomSrl { get; set; }
        public string PsuSrl { get; set; }
        public string RfidSrl { get; set; }
        public string CameraSrl { get; set; }
        public string SmdSrl { get; set; }
    }

    // ADDED: request DTO for the Connectivity upsert - see the comment on
    // ICamSerialComponentsController.Upsert for why a DTO is used rather than
    // binding directly to the Connectivity entity (keeps ConnId/
    // ICamSerialNumber/Date out of what a client can set directly).
    public class ConnectivityRequest
    {
        public string WiFiIp { get; set; }
        public string EthernetIp { get; set; }
        public string LanIp { get; set; }
        public string ThreeGIp { get; set; }
        public string Trigger { get; set; }
    }
}
