using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static Scene_WebAPIvegpontok.DTOs.EventPhotoDtos;

namespace Scene_WebAPIvegpontok.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EventPhotoController : ControllerBase
    {
        private readonly EventPhotoService _eventPhotoService;

        public EventPhotoController(EventPhotoService eventPhotoService)
        {
            _eventPhotoService = eventPhotoService;
        }

        // GET: api/EventPhoto
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllEventPhotos()
        {
            try
            {
                List<EventPhotoResponseDto> photos = await _eventPhotoService.GetAllEventPhotosAsync();
                return Ok(photos);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba történt a képek lekérése során: {ex.Message}");
            }
        }

        // GET: api/EventPhoto/event/1 (Adott esemény jóváhagyott galériája - nyilvános)
        [HttpGet("event/{eventId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetApprovedPhotosByEventId(uint eventId)
        {
            try
            {
                List<EventPhotoResponseDto> photos = await _eventPhotoService.GetApprovedPhotosByEventIdAsync(eventId);
                return Ok(photos);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az esemény képeinek lekérése során: {ex.Message}");
            }
        }

        // GET: api/EventPhoto/my-photos (Bejelentkezett felhasználó saját feltöltései)
        [HttpGet("my-photos")]
        [Authorize]
        public async Task<IActionResult> GetMyPhotos()
        {
            try
            {
                uint currentUserId = this.GetCurrentUserId();
                List<EventPhotoResponseDto> photos = await _eventPhotoService.GetPhotosByUserIdAsync(currentUserId);
                return Ok(photos);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a saját képek lekérése során: {ex.Message}");
            }
        }

        // GET: api/EventPhoto/pending (Moderálási lista - csak Organizer és Admin)
        [HttpGet("pending")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> GetPendingPhotos()
        {
            try
            {
                List<EventPhotoResponseDto> photos = await _eventPhotoService.GetPendingPhotosAsync();
                return Ok(photos);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a jóváhagyásra váró képek lekérése során: {ex.Message}");
            }
        }

        // GET: api/EventPhoto/GetById/1
        [HttpGet("GetById/{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetEventPhotoById(uint id)
        {
            try
            {
                EventPhotoResponseDto? photo = await _eventPhotoService.GetEventPhotoByIdAsync(id);
                if (photo != null)
                {
                    return Ok(photo);
                }
                return NotFound($"Nincs kép a megadott azonosítóval: {id}");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kérés teljesítése közben: {ex.Message}");
            }
        }

        // POST: api/EventPhoto (Biztonságos UserId felülírással)
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> PostEventPhoto([FromBody] CreateEventPhotoDto dto)
        {
            try
            {
                uint currentUserId = this.GetCurrentUserId();
                var (siker, errorMessage) = await _eventPhotoService.CreateEventPhotoAsync(currentUserId, dto);
                if (siker)
                {
                    return Ok("A kép feltöltése sikeresen megtörtént (jóváhagyásra vár).");
                }
                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kép feltöltése során: {ex.Message}");
            }
        }

        // PUT: api/EventPhoto/1 (Moderálás és automatikus XP jóváírás)
        [HttpPut("{id}")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> PutEventPhoto(uint id, [FromBody] UpdateEventPhotoDto dto)
        {
            try
            {
                var (siker, errorMessage) = await _eventPhotoService.UpdateEventPhotoAsync(id, dto);
                if (siker)
                {
                    return Ok("A kép állapota és XP értéke sikeresen frissült.");
                }
                return NotFound(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kép módosítása során: {ex.Message}");
            }
        }

        // DELETE: api/EventPhoto/1 (Csak a feltöltő, az esemény szervezője vagy Admin)
        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteEventPhoto(uint id)
        {
            try
            {
                EventPhotoResponseDto? photo = await _eventPhotoService.GetEventPhotoByIdAsync(id);
                if (photo == null)
                {
                    return NotFound($"Nincs kép a megadott azonosítóval: {id}");
                }

                uint currentUserId = this.GetCurrentUserId();
                bool isAdmin = this.IsAdmin();
                uint? organizerId = await _eventPhotoService.GetEventOrganizerIdByPhotoIdAsync(id);

                bool isOwner = photo.UserId == currentUserId;
                bool isOrganizer = organizerId.HasValue && organizerId.Value == currentUserId;

                if (!isAdmin && !isOwner && !isOrganizer)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "Nincs jogosultságod a kép törlésére.");
                }

                bool siker = await _eventPhotoService.DeleteEventPhotoAsync(id);
                if (siker)
                {
                    return Ok("A kép sikeresen törölve lett.");
                }
                return BadRequest("Nem sikerült a kép törlése.");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kép törlése során: {ex.Message}");
            }
        }
    }
}
