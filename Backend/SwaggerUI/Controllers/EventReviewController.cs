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
    public class EventReviewController : ControllerBase
    {
        private readonly EventReviewService _eventReviewService;

        public EventReviewController(EventReviewService eventReviewService)
        {
            _eventReviewService = eventReviewService;
        }

        // GET: api/EventReview
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllEventReviews()
        {
            try
            {
                List<EventReviewResponseDto> reviews = await _eventReviewService.GetAllEventReviewsAsync();
                return Ok(reviews);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba történt az értékelések lekérése során: {ex.Message}");
            }
        }

        // GET: api/EventReview/event/1 (Nyilvános - adott esemény összes értékelése)
        [HttpGet("event/{eventId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetReviewsByEventId(uint eventId)
        {
            try
            {
                List<EventReviewResponseDto> reviews = await _eventReviewService.GetReviewsByEventIdAsync(eventId);
                return Ok(reviews);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az esemény értékeléseinek lekérése során: {ex.Message}");
            }
        }

        // GET: api/EventReview/event/1/summary (Nyilvános - átlagos értékelés és darabszám)
        [HttpGet("event/{eventId}/summary")]
        [AllowAnonymous]
        public async Task<IActionResult> GetEventReviewSummary(uint eventId)
        {
            try
            {
                EventReviewSummaryDto summary = await _eventReviewService.GetEventReviewSummaryAsync(eventId);
                return Ok(summary);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az értékelések összegzése során: {ex.Message}");
            }
        }

        // GET: api/EventReview/my-reviews (Bejelentkezett felhasználó saját értékelései)
        [HttpGet("my-reviews")]
        [Authorize]
        public async Task<IActionResult> GetMyReviews()
        {
            try
            {
                uint currentUserId = this.GetCurrentUserId();
                List<EventReviewResponseDto> reviews = await _eventReviewService.GetReviewsByUserIdAsync(currentUserId);
                return Ok(reviews);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a saját értékelések lekérése során: {ex.Message}");
            }
        }

        // GET: api/EventReview/GetById/1
        [HttpGet("GetById/{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetEventReviewById(uint id)
        {
            try
            {
                EventReviewResponseDto? review = await _eventReviewService.GetEventReviewByIdAsync(id);
                if (review != null)
                {
                    return Ok(review);
                }
                return NotFound($"Nincs értékelés a megadott azonosítóval: {id}");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kérés teljesítése közben: {ex.Message}");
            }
        }

        // POST: api/EventReview (Biztonságos UserId felülírással és duplikáció-szűréssel)
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> PostEventReview([FromBody] CreateEventReviewDto dto)
        {
            try
            {
                uint currentUserId = this.GetCurrentUserId();
                var (siker, errorMessage, isDuplicate) = await _eventReviewService.CreateEventReviewAsync(currentUserId, dto);

                if (siker)
                {
                    return Ok("Az értékelés sikeresen létrejött.");
                }

                if (isDuplicate)
                {
                    return Conflict(errorMessage);
                }

                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az értékelés létrehozása során: {ex.Message}");
            }
        }

        // PUT: api/EventReview/1 (Csak a szerző vagy Admin)
        [HttpPut("{id}")]
        [Authorize]
        public async Task<IActionResult> PutEventReview(uint id, [FromBody] UpdateEventReviewDto dto)
        {
            try
            {
                EventReviewResponseDto? existingReview = await _eventReviewService.GetEventReviewByIdAsync(id);
                if (existingReview == null)
                {
                    return NotFound($"Nincs értékelés a megadott azonosítóval: {id}");
                }

                uint currentUserId = this.GetCurrentUserId();
                bool isAdmin = this.IsAdmin();

                if (!isAdmin && existingReview.UserId != currentUserId)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "Nincs jogosultságod más felhasználó értékelésének módosítására.");
                }

                var (siker, errorMessage) = await _eventReviewService.UpdateEventReviewAsync(id, dto);
                if (siker)
                {
                    return Ok("Az értékelés sikeresen frissült.");
                }
                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az értékelés módosítása során: {ex.Message}");
            }
        }

        // DELETE: api/EventReview/1 (Csak a szerző vagy Admin)
        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteEventReview(uint id)
        {
            try
            {
                EventReviewResponseDto? existingReview = await _eventReviewService.GetEventReviewByIdAsync(id);
                if (existingReview == null)
                {
                    return NotFound($"Nincs értékelés a megadott azonosítóval: {id}");
                }

                uint currentUserId = this.GetCurrentUserId();
                bool isAdmin = this.IsAdmin();

                if (!isAdmin && existingReview.UserId != currentUserId)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "Nincs jogosultságod más felhasználó értékelésének törlésére.");
                }

                bool siker = await _eventReviewService.DeleteEventReviewAsync(id);
                if (siker)
                {
                    return Ok("Az értékelés sikeresen törölve lett.");
                }
                return BadRequest("Nem sikerült az értékelés törlése.");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az értékelés törlése során: {ex.Message}");
            }
        }
    }
}
