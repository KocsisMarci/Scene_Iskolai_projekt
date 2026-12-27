using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Services;

namespace Scene_WebAPIvegpontok.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class BookingController : ControllerBase
    {
        private readonly BookingService _bookingService;

        public BookingController(BookingService bookingService)
        {
            _bookingService = bookingService;
        }

        [HttpGet("my-bookings")]
        public async Task<IActionResult> GetMyBookings()
        {
            try
            {
                uint currentUserId = this.GetCurrentUserId();
                List<BookingResponseDto> list = await _bookingService.GetBookingsByUserIdAsync(currentUserId);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a saját foglalások lekérése során: {ex.Message}");
            }
        }

        [HttpGet("event/{eventId}")]
        [Authorize(Roles = "Admin,Organizer")]
        public async Task<IActionResult> GetBookingsByEventId(uint eventId)
        {
            try
            {
                List<BookingResponseDto> list = await _bookingService.GetBookingsByEventIdAsync(eventId);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az esemény foglalásainak lekérése során: {ex.Message}");
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllBookings()
        {
            try
            {
                List<BookingResponseDto> list = await _bookingService.GetAllBookingsAsync();
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a foglalások lekérése során: {ex.Message}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateBooking([FromBody] CreateBookingDto dto)
        {
            try
            {
                uint currentUserId = this.GetCurrentUserId();

                var (success, errorMessage, isDuplicate) = await _bookingService.CreateBookingAsync(currentUserId, dto);

                if (success)
                {
                    return Ok(new { message = "Sikeres jelentkezés az eseményre!" });
                }

                if (isDuplicate)
                {
                    return Conflict(new { message = errorMessage });
                }

                return BadRequest(new { message = errorMessage });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = $"Szerver hiba történt: {ex.Message}" });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBooking(uint id)
        {
            try
            {
                BookingResponseDto? booking = await _bookingService.GetBookingByIdAsync(id);
                if (booking == null) return NotFound("A foglalás nem található.");

                uint currentUserId = this.GetCurrentUserId();
                bool isAdmin = this.IsAdmin();

                if (!isAdmin && booking.UserId != currentUserId)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "Nincs jogosultságod más foglalásának törlésére.");
                }

                bool siker = await _bookingService.DeleteBookingAsync(id);
                if (siker) return Ok("A foglalás törölve lett.");
                return BadRequest("A törlés nem sikerült.");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a törlés során: {ex.Message}");
            }
        }

        [HttpGet("my-bookings/{eventId}")]
        public async Task<IActionResult> GetMyBookingByEventId(uint eventId)
        {
            try
            {
                uint currentUserId = this.GetCurrentUserId();
                BookingResponseDto? booking = await _bookingService.GetMyBookingByEventIdAsync(currentUserId, eventId);
                if (booking == null) return NotFound("Nem jelentkeztél erre az eseményre.");
                return Ok(booking);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a lekérdezés során: {ex.Message}");
            }
        }

        [HttpGet("event/{eventId}/count")]
        [AllowAnonymous]
        public async Task<IActionResult> GetBookingCountByEventId(uint eventId)
        {
            try
            {
                int count = await _bookingService.GetBookingCountByEventIdAsync(eventId);
                return Ok(new { eventId, count });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a létszám lekérése során: {ex.Message}");
            }
        }

        [HttpDelete("event/{eventId}")]
        public async Task<IActionResult> DeleteMyBookingByEventId(uint eventId)
        {
            try
            {
                uint currentUserId = this.GetCurrentUserId();
                bool siker = await _bookingService.DeleteBookingByEventIdAsync(currentUserId, eventId);
                if (siker) return Ok("A jelentkezésed sikeresen törölve lett.");
                return NotFound("Nincs aktív jelentkezésed erre az eseményre.");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a törlés során: {ex.Message}");
            }
        }

        [HttpGet("event/{eventId}/attendees")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAttendeesByEventId(uint eventId)
        {
            try
            {
                List<BookingAttendeeDto> attendees = await _bookingService.GetAttendeesByEventIdAsync(eventId);
                return Ok(attendees);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a jelentkezők listájának lekérése során: {ex.Message}");
            }
        }
    }
}