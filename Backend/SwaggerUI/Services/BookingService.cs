using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Models;

namespace Scene_WebAPIvegpontok.Services
{
    public class BookingService
    {
        private readonly SceneContext _context;

        public BookingService(SceneContext context)
        {
            _context = context;
        }

        public async Task<List<BookingResponseDto>> GetAllBookingsAsync()
        {
            return await _context.Bookings
                .Include(b => b.User)
                .Select(b => new BookingResponseDto
                {
                    BookingId = b.BookingId,
                    UserId = b.UserId,
                    Username = b.User != null ? b.User.Username : null,
                    EventId = b.EventId,
                    Status = b.Status,
                    CreatedAt = b.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<BookingResponseDto?> GetBookingByIdAsync(uint id)
        {
            return await _context.Bookings
                .Include(b => b.User)
                .Where(b => b.BookingId == id)
                .Select(b => new BookingResponseDto
                {
                    BookingId = b.BookingId,
                    UserId = b.UserId,
                    Username = b.User != null ? b.User.Username : null,
                    EventId = b.EventId,
                    Status = b.Status,
                    CreatedAt = b.CreatedAt
                })
                .FirstOrDefaultAsync();
        }

        public async Task<List<BookingResponseDto>> GetBookingsByUserIdAsync(uint userId)
        {
            return await _context.Bookings
                .Include(b => b.User)
                .Where(b => b.UserId == userId)
                .Select(b => new BookingResponseDto
                {
                    BookingId = b.BookingId,
                    UserId = b.UserId,
                    Username = b.User != null ? b.User.Username : null,
                    EventId = b.EventId,
                    Status = b.Status,
                    CreatedAt = b.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<List<BookingResponseDto>> GetBookingsByEventIdAsync(uint eventId)
        {
            return await _context.Bookings
                .Include(b => b.User)
                .Where(b => b.EventId == eventId)
                .Select(b => new BookingResponseDto
                {
                    BookingId = b.BookingId,
                    UserId = b.UserId,
                    Username = b.User != null ? b.User.Username : null,
                    EventId = b.EventId,
                    Status = b.Status,
                    CreatedAt = b.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<(bool Success, string ErrorMessage, bool IsDuplicate)> CreateBookingAsync(uint userId, CreateBookingDto dto)
        {
            var targetEvent = await _context.Events.FirstOrDefaultAsync(e => e.EventId == dto.EventId);
            if (targetEvent == null)
            {
                return (false, "A megadott esemény nem található.", false);
            }

            if (targetEvent.Status == "Cancelled")
            {
                return (false, "Ez az esemény sajnos elmarad, már nem lehet rá jelentkezni.", false);
            }

            // 2. Duplikált jelentkezés megelőzése
            var alreadyBooked = await _context.Bookings.AnyAsync(b => b.UserId == userId && b.EventId == dto.EventId);
            if (alreadyBooked)
            {
                return (false, "Erre az eseményre már regisztráltál korábban!", true);
            }

            // 3. Férőhely (MaxCapacity) ellenőrzése (ha 0, akkor korlátlan)
            if (targetEvent.MaxCapacity > 0)
            {
                var currentCount = await _context.Bookings.CountAsync(b => b.EventId == dto.EventId);
                if (currentCount >= targetEvent.MaxCapacity)
                {
                    return (false, "Sajnos ez az esemény már megtelt.", false);
                }
            }

            var booking = new Booking
            {
                UserId = userId,
                EventId = dto.EventId,
                Status = string.IsNullOrEmpty(dto.Status) ? "Going" : dto.Status,
                CreatedAt = DateTime.UtcNow
            };

            _context.Bookings.Add(booking);
            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, string.Empty, false);
        }

        public async Task<bool> UpdateBookingAsync(uint id, UpdateBookingDto dto)
        {
            var existingBooking = await _context.Bookings.FirstOrDefaultAsync(b => b.BookingId == id);
            if (existingBooking == null)
            {
                return false;
            }

            existingBooking.Status = dto.Status;

            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> DeleteBookingAsync(uint id)
        {
            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.BookingId == id);
            if (booking == null)
            {
                return false;
            }

            _context.Bookings.Remove(booking);
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<BookingResponseDto?> GetMyBookingByEventIdAsync(uint userId, uint eventId)
        {
            return await _context.Bookings
                .Include(b => b.User)
                .Where(b => b.UserId == userId && b.EventId == eventId)
                .Select(b => new BookingResponseDto
                {
                    BookingId = b.BookingId,
                    UserId = b.UserId,
                    Username = b.User != null ? b.User.Username : null,
                    EventId = b.EventId,
                    Status = b.Status,
                    CreatedAt = b.CreatedAt
                })
                .FirstOrDefaultAsync();
        }

        public async Task<int> GetBookingCountByEventIdAsync(uint eventId)
        {
            return await _context.Bookings.CountAsync(b => b.EventId == eventId);
        }

        public async Task<bool> DeleteBookingByEventIdAsync(uint userId, uint eventId)
        {
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.UserId == userId && b.EventId == eventId);

            if (booking == null) return false;

            _context.Bookings.Remove(booking);
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<List<BookingAttendeeDto>> GetAttendeesByEventIdAsync(uint eventId)
        {
            return await _context.Bookings
                .Include(b => b.User)
                .Where(b => b.EventId == eventId && b.User != null)
                .Select(b => new BookingAttendeeDto
                {
                    Username = b.User!.Username,
                    Status = b.Status
                })
                .ToListAsync();
        }
    }
}