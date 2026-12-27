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
    public class PerformanceController : ControllerBase
    {
        private readonly PerformanceService _performanceService;

        public PerformanceController(PerformanceService performanceService)
        {
            _performanceService = performanceService;
        }

        // GET: api/Performance
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllPerformances()
        {
            try
            {
                List<PerformanceResponseDto> list = await _performanceService.GetAllPerformancesAsync();
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a fellépések lekérése során: {ex.Message}");
            }
        }

        [HttpGet("event/{eventId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPerformancesByEventId(uint eventId)
        {
            try
            {
                List<PerformanceResponseDto> list = await _performanceService.GetPerformancesByEventIdAsync(eventId);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az esemény programjának lekérése során: {ex.Message}");
            }
        }

        [HttpGet("artist/{artistId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPerformancesByArtistId(uint artistId)
        {
            try
            {
                List<PerformanceResponseDto> list = await _performanceService.GetPerformancesByArtistIdAsync(artistId);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az előadó fellépéseinek lekérése során: {ex.Message}");
            }
        }

        // GET: api/Performance/GetById/1
        [HttpGet("GetById/{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPerformanceById(uint id)
        {
            try
            {
                PerformanceResponseDto? dto = await _performanceService.GetPerformanceByIdAsync(id);
                if (dto != null)
                {
                    return Ok(dto);
                }
                return NotFound($"Nincs fellépés a megadott azonosítóval: {id}");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kérés teljesítése közben: {ex.Message}");
            }
        }

        // POST: api/Performance (Csak a saját eseményhez tartozó Organizer vagy Admin)
        [HttpPost]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> PostPerformance([FromBody] CreatePerformanceDto dto)
        {
            try
            {
                uint? organizerId = await _performanceService.GetEventOrganizerIdAsync(dto.EventId);
                if (organizerId == null)
                {
                    return NotFound("A megadott esemény nem található.");
                }

                uint currentUserId = this.GetCurrentUserId();
                bool isAdmin = this.IsAdmin();

                if (!isAdmin && organizerId.Value != currentUserId)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "Nincs jogosultságod más szervező eseményéhez fellépést hozzáadni.");
                }

                var (siker, errorMessage, isConflict) = await _performanceService.CreatePerformanceAsync(dto);
                if (siker)
                {
                    return Ok("A fellépés sikeresen létrejött.");
                }

                if (isConflict)
                {
                    return Conflict(errorMessage);
                }

                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a fellépés létrehozása során: {ex.Message}");
            }
        }

        // PUT: api/Performance/1 (Csak a saját eseményhez tartozó Organizer vagy Admin)
        [HttpPut("{id}")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> PutPerformance(uint id, [FromBody] UpdatePerformanceDto dto)
        {
            try
            {
                PerformanceResponseDto? existing = await _performanceService.GetPerformanceByIdAsync(id);
                if (existing == null)
                {
                    return NotFound($"Nincs fellépés a megadott azonosítóval: {id}");
                }

                uint? organizerId = await _performanceService.GetEventOrganizerIdAsync(existing.EventId);
                uint currentUserId = this.GetCurrentUserId();
                bool isAdmin = this.IsAdmin();

                if (!isAdmin && organizerId != currentUserId)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "Nincs jogosultságod más szervező eseményének fellépéseit módosítani.");
                }

                var (siker, errorMessage, isConflict) = await _performanceService.UpdatePerformanceAsync(id, dto);
                if (siker)
                {
                    return Ok("A fellépés adatai frissültek.");
                }

                if (isConflict)
                {
                    return Conflict(errorMessage);
                }

                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a módosítás során: {ex.Message}");
            }
        }

        // DELETE: api/Performance/1 (Csak a saját eseményhez tartozó Organizer vagy Admin)
        [HttpDelete("{id}")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> DeletePerformance(uint id)
        {
            try
            {
                PerformanceResponseDto? existing = await _performanceService.GetPerformanceByIdAsync(id);
                if (existing == null)
                {
                    return NotFound($"Nincs fellépés a megadott azonosítóval: {id}");
                }

                uint? organizerId = await _performanceService.GetEventOrganizerIdAsync(existing.EventId);
                uint currentUserId = this.GetCurrentUserId();
                bool isAdmin = this.IsAdmin();

                if (!isAdmin && organizerId != currentUserId)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "Nincs jogosultságod más szervező eseményéről fellépést törölni.");
                }

                bool siker = await _performanceService.DeletePerformanceAsync(id);
                if (siker)
                {
                    return Ok("A fellépés sikeresen törölve lett.");
                }
                return BadRequest("Nem sikerült a fellépés törlése.");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a törlés során: {ex.Message}");
            }
        }
    }
}
