using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Scene_WebAPIvegpontok.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EventVendorController : ControllerBase
    {
        private readonly EventVendorService _eventVendorService;

        public EventVendorController(EventVendorService eventVendorService)
        {
            _eventVendorService = eventVendorService;
        }

        // GET: api/EventVendor
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllEventVendors()
        {
            try
            {
                List<EventVendorResponseDto> list = await _eventVendorService.GetAllEventVendorsAsync();
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a hozzárendelések lekérése során: {ex.Message}");
            }
        }

        [HttpGet("event/{eventId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetVendorsByEventId(uint eventId)
        {
            try
            {
                List<EventVendorResponseDto> list = await _eventVendorService.GetVendorsByEventIdAsync(eventId);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az esemény árusainak lekérése során: {ex.Message}");
            }
        }

        // GET: api/EventVendor/vendor/2 (Nyilvános - adott árus eseményei)
        [HttpGet("vendor/{vendorId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetEventsByVendorId(uint vendorId)
        {
            try
            {
                List<EventVendorResponseDto> list = await _eventVendorService.GetEventsByVendorIdAsync(vendorId);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az árus eseményeinek lekérése során: {ex.Message}");
            }
        }

        // GET: api/EventVendor/GetByIds/1/2 (Nyilvános)
        [HttpGet("GetByIds/{eventId}/{vendorId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetEventVendorByIds(uint eventId, uint vendorId)
        {
            try
            {
                EventVendorResponseDto? dto = await _eventVendorService.GetEventVendorByIdsAsync(eventId, vendorId);
                if (dto != null)
                {
                    return Ok(dto);
                }
                return NotFound($"Nincs hozzárendelés a megadott esemény ({eventId}) és árus ({vendorId}) között.");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kérés teljesítése közben: {ex.Message}");
            }
        }

        // POST: api/EventVendor (Csak a saját eseményhez tartozó Organizer vagy Admin)
        [HttpPost]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> PostEventVendor([FromBody] CreateEventVendorDto dto)
        {
            try
            {
                uint? organizerId = await _eventVendorService.GetEventOrganizerIdAsync(dto.EventId);
                if (organizerId == null)
                {
                    return NotFound("A megadott esemény nem található.");
                }

                uint currentUserId = this.GetCurrentUserId();
                bool isAdmin = this.IsAdmin();

                if (!isAdmin && organizerId.Value != currentUserId)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "Nincs jogosultságod más szervező eseményéhez árust hozzárendelni.");
                }

                var (siker, errorMessage, isConflict) = await _eventVendorService.CreateEventVendorAsync(dto);
                if (siker)
                {
                    return Ok("Az árus sikeresen hozzá lett rendelve az eseményhez.");
                }

                if (isConflict)
                {
                    return Conflict(errorMessage);
                }

                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a hozzárendelés létrehozása során: {ex.Message}");
            }
        }

        // PUT: api/EventVendor/1/2 (Csak a saját eseményhez tartozó Organizer vagy Admin)
        [HttpPut("{eventId}/{vendorId}")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> PutEventVendor(uint eventId, uint vendorId, [FromBody] UpdateEventVendorDto dto)
        {
            try
            {
                uint? organizerId = await _eventVendorService.GetEventOrganizerIdAsync(eventId);
                if (organizerId == null)
                {
                    return NotFound("A megadott esemény nem található.");
                }

                uint currentUserId = this.GetCurrentUserId();
                bool isAdmin = this.IsAdmin();

                if (!isAdmin && organizerId.Value != currentUserId)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "Nincs jogosultságod más szervező eseményének standhelyeit módosítani.");
                }

                var (siker, errorMessage, isConflict) = await _eventVendorService.UpdateEventVendorAsync(eventId, vendorId, dto);
                if (siker)
                {
                    return Ok("A hozzárendelés adatai (helyszín) frissültek.");
                }

                if (isConflict)
                {
                    return Conflict(errorMessage);
                }

                return NotFound(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a módosítás során: {ex.Message}");
            }
        }

        // DELETE: api/EventVendor/1/2 (Csak a saját eseményhez tartozó Organizer vagy Admin)
        [HttpDelete("{eventId}/{vendorId}")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> DeleteEventVendor(uint eventId, uint vendorId)
        {
            try
            {
                uint? organizerId = await _eventVendorService.GetEventOrganizerIdAsync(eventId);
                if (organizerId == null)
                {
                    return NotFound("A megadott esemény nem található.");
                }

                uint currentUserId = this.GetCurrentUserId();
                bool isAdmin = this.IsAdmin();

                if (!isAdmin && organizerId.Value != currentUserId)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "Nincs jogosultságod más szervező eseményéről árust törölni.");
                }

                bool siker = await _eventVendorService.DeleteEventVendorAsync(eventId, vendorId);
                if (siker)
                {
                    return Ok("A hozzárendelés sikeresen törölve lett.");
                }
                return NotFound($"Nincs hozzárendelés a megadott azonosítókkal: {eventId}, {vendorId}");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a törlés során: {ex.Message}");
            }
        }
    }
}
