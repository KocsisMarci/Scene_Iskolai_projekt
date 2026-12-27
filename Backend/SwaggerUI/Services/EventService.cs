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

        public async Task<List<EventResponseDto>> GetAllEventsAsync()
        {
            return await _context.Events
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
                    Status = e.Status,
                    CoverImageUrl = e.CoverImageUrl
                })
                .FirstOrDefaultAsync();
        }

        public async Task<bool> CreateEventAsync(CreateEventDto dto)
        {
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
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> UpdateEventAsync(uint id, UpdateEventDto dto)
        {
            var existingEvent = await _context.Events.FirstOrDefaultAsync(e => e.EventId == id);
            if (existingEvent == null) return false;

            existingEvent.Name = dto.Name;
            existingEvent.Description = dto.Description;
            existingEvent.Location = dto.Location;
            existingEvent.StartDate = dto.StartDate;
            existingEvent.EndDate = dto.EndDate;
            existingEvent.Category = dto.Category;
            existingEvent.MaxCapacity = dto.MaxCapacity;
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