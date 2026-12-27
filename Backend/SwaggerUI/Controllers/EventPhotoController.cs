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

        // POST: api/EventPhoto
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> PostEventPhoto([FromBody] CreateEventPhotoDto dto)
        {
            try
            {
                bool siker = await _eventPhotoService.CreateEventPhotoAsync(dto);
                if (siker)
                {
                    return Ok("A kép feltöltése sikeresen megtörtént (jóváhagyásra vár).");
                }
                return BadRequest("Nem sikerült feltölteni a képet.");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kép feltöltése során: {ex.Message}");
            }
        }

        // PUT: api/EventPhoto/1
        [HttpPut("{id}")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> PutEventPhoto(uint id, [FromBody] UpdateEventPhotoDto dto)
        {
            try
            {
                bool siker = await _eventPhotoService.UpdateEventPhotoAsync(id, dto);
                if (siker)
                {
                    return Ok("A kép állapota és XP értéke sikeresen frissült.");
                }
                return NotFound($"Nincs kép a megadott azonosítóval ({id}), vagy nem sikerült a módosítás.");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kép módosítása során: {ex.Message}");
            }
        }

        // DELETE: api/EventPhoto/1
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEventPhoto(uint id)
        {
            try
            {
                bool siker = await _eventPhotoService.DeleteEventPhotoAsync(id);
                if (siker)
                {
                    return Ok("A kép sikeresen törölve lett.");
                }
                return NotFound($"Nincs kép a megadott azonosítóval: {id}");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kép törlése során: {ex.Message}");
            }
        }
    }
}
