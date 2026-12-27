using Microsoft.EntityFrameworkCore;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Scene_WebAPIvegpontok.Services
{
    public class EventService
    {
        private readonly SceneContext _context;

        public EventService(SceneContext context)
        {
            _context = context;
        }

        public async Task<List<EventResponseDto>> GetAllEventsAsync(
            string? category = null,
            string? location = null,
            string? search = null,
            bool onlyUpcoming = false)
        {
            var query = _context.Events.AsQueryable();

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(e => e.Category != null && e.Category.ToLower() == category.ToLower());
            }

            if (!string.IsNullOrWhiteSpace(location))
            {
                query = query.Where(e => e.Location != null && e.Location.ToLower().Contains(location.ToLower()));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.ToLower();
                query = query.Where(e =>
                    e.Name.ToLower().Contains(term) ||
                    (e.Description != null && e.Description.ToLower().Contains(term)));
            }

            if (onlyUpcoming)
            {
                var now = DateTime.UtcNow;
                query = query.Where(e => e.StartDate >= now && e.Status != "Cancelled");
            }

            return await query
                .OrderBy(e => e.StartDate)
                .Select(e => new EventResponseDto
                {
                    EventId = e.EventId,
                    Name = e.Name,
                    Description = e.Description,
                    Location = e.Location,
                    OrganizerId = e.OrganizerId,
                    StartDate = e.StartDate,
                    EndDate = e.EndDate,
                    Category = e.Category,
                    MaxCapacity = e.MaxCapacity,
                    CurrentAttendeesCount = _context.Bookings.Count(b => b.EventId == e.EventId),
                    Status = e.Status,
                    CoverImageUrl = e.CoverImageUrl
                })
                .ToListAsync();
        }

        public async Task<List<EventResponseDto>> GetEventsByOrganizerIdAsync(uint organizerId)
        {
            return await _context.Events
                .Where(e => e.OrganizerId == organizerId)
                .OrderByDescending(e => e.CreatedAt)
                .Select(e => new EventResponseDto
                {
                    EventId = e.EventId,
                    Name = e.Name,
                    Description = e.Description,
                    Location = e.Location,
                    OrganizerId = e.OrganizerId,
                    StartDate = e.StartDate,
                    EndDate = e.EndDate,
                    Category = e.Category,
                    MaxCapacity = e.MaxCapacity,
                    CurrentAttendeesCount = _context.Bookings.Count(b => b.EventId == e.EventId),
                    Status = e.Status,
                    CoverImageUrl = e.CoverImageUrl
                })
                .ToListAsync();
        }

        public async Task<EventResponseDto?> GetEventByIdAsync(uint id)
        {
            return await _context.Events
                .Where(e => e.EventId == id)
                .Select(e => new EventResponseDto
                {
                    EventId = e.EventId,
                    Name = e.Name,
                    Description = e.Description,
                    Location = e.Location,
                    OrganizerId = e.OrganizerId,
                    StartDate = e.StartDate,
                    EndDate = e.EndDate,
                    Category = e.Category,
                    MaxCapacity = e.MaxCapacity,
                    CurrentAttendeesCount = _context.Bookings.Count(b => b.EventId == e.EventId),
                    Status = e.Status,
                    CoverImageUrl = e.CoverImageUrl
                })
                .FirstOrDefaultAsync();
        }

        public async Task<(bool Success, string ErrorMessage)> CreateEventAsync(CreateEventDto dto)
        {
            if (dto.EndDate < dto.StartDate)
            {
                return (false, "A befejezési dátum nem lehet korábbi, mint a kezdési dátum.");
            }

            if (dto.MaxCapacity < 0)
            {
                return (false, "A maximális férőhely nem lehet negatív.");
            }

            var newEvent = new Event
            {
                Name = dto.Name,
                Description = dto.Description,
                Location = dto.Location,
                OrganizerId = dto.OrganizerId,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Category = dto.Category,
                MaxCapacity = dto.MaxCapacity,
                Status = "Published",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Events.Add(newEvent);
            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült létrehozni a rendezvényt.");
        }

        public async Task<(bool Success, string ErrorMessage)> UpdateEventAsync(uint id, UpdateEventDto dto)
        {
            if (dto.EndDate < dto.StartDate)
            {
                return (false, "A befejezési dátum nem lehet korábbi, mint a kezdési dátum.");
            }

            if (dto.MaxCapacity < 0)
            {
                return (false, "A maximális férőhely nem lehet negatív.");
            }

            var existingEvent = await _context.Events.FirstOrDefaultAsync(e => e.EventId == id);
            if (existingEvent == null)
            {
                return (false, "A megadott esemény nem található.");
            }

            existingEvent.Name = dto.Name;
            existingEvent.Description = dto.Description;
            existingEvent.Location = dto.Location;
            existingEvent.StartDate = dto.StartDate;
            existingEvent.EndDate = dto.EndDate;
            existingEvent.Category = dto.Category;
            existingEvent.MaxCapacity = dto.MaxCapacity;
            existingEvent.UpdatedAt = DateTime.UtcNow;

            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült a módosítás.");
        }

        public async Task<bool> CancelEventAsync(uint id)
        {
            var existingEvent = await _context.Events.FirstOrDefaultAsync(e => e.EventId == id);
            if (existingEvent == null) return false;

            existingEvent.Status = "Cancelled";
            existingEvent.UpdatedAt = DateTime.UtcNow;

            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> DeleteEventAsync(uint id)
        {
            var existingEvent = await _context.Events.FirstOrDefaultAsync(e => e.EventId == id);
            if (existingEvent == null) return false;

            _context.Events.Remove(existingEvent);
            return await _context.SaveChangesAsync() > 0;
        }
    }
}