using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Models;

namespace Scene_WebAPIvegpontok.Services
{
    public class PerformanceService
    {
        private readonly SceneContext _context;

        public PerformanceService(SceneContext context)
        {
            _context = context;
        }

        public async Task<List<PerformanceResponseDto>> GetAllPerformancesAsync()
        {
            return await _context.Performances
                .Include(p => p.Event)
                .Include(p => p.Artist)
                .OrderBy(p => p.StartTime)
                .Select(p => new PerformanceResponseDto
                {
                    PerformanceId = p.PerformanceId,
                    EventId = p.EventId,
                    EventName = p.Event != null ? p.Event.Name : null,
                    ArtistId = p.ArtistId,
                    ArtistName = p.Artist != null ? p.Artist.Name : null,
                    StageName = p.StageName,
                    StartTime = p.StartTime,
                    EndTime = p.EndTime
                })
                .ToListAsync();
        }

        public async Task<List<PerformanceResponseDto>> GetPerformancesByEventIdAsync(uint eventId)
        {
            return await _context.Performances
                .Include(p => p.Event)
                .Include(p => p.Artist)
                .Where(p => p.EventId == eventId)
                .OrderBy(p => p.StartTime)
                .Select(p => new PerformanceResponseDto
                {
                    PerformanceId = p.PerformanceId,
                    EventId = p.EventId,
                    EventName = p.Event != null ? p.Event.Name : null,
                    ArtistId = p.ArtistId,
                    ArtistName = p.Artist != null ? p.Artist.Name : null,
                    StageName = p.StageName,
                    StartTime = p.StartTime,
                    EndTime = p.EndTime
                })
                .ToListAsync();
        }

        public async Task<List<PerformanceResponseDto>> GetPerformancesByArtistIdAsync(uint artistId)
        {
            return await _context.Performances
                .Include(p => p.Event)
                .Include(p => p.Artist)
                .Where(p => p.ArtistId == artistId)
                .OrderBy(p => p.StartTime)
                .Select(p => new PerformanceResponseDto
                {
                    PerformanceId = p.PerformanceId,
                    EventId = p.EventId,
                    EventName = p.Event != null ? p.Event.Name : null,
                    ArtistId = p.ArtistId,
                    ArtistName = p.Artist != null ? p.Artist.Name : null,
                    StageName = p.StageName,
                    StartTime = p.StartTime,
                    EndTime = p.EndTime
                })
                .ToListAsync();
        }

        public async Task<PerformanceResponseDto?> GetPerformanceByIdAsync(uint id)
        {
            return await _context.Performances
                .Include(p => p.Event)
                .Include(p => p.Artist)
                .Where(p => p.PerformanceId == id)
                .Select(p => new PerformanceResponseDto
                {
                    PerformanceId = p.PerformanceId,
                    EventId = p.EventId,
                    EventName = p.Event != null ? p.Event.Name : null,
                    ArtistId = p.ArtistId,
                    ArtistName = p.Artist != null ? p.Artist.Name : null,
                    StageName = p.StageName,
                    StartTime = p.StartTime,
                    EndTime = p.EndTime
                })
                .FirstOrDefaultAsync();
        }

        public async Task<uint?> GetEventOrganizerIdAsync(uint eventId)
        {
            return await _context.Events
                .Where(e => e.EventId == eventId)
                .Select(e => (uint?)e.OrganizerId)
                .FirstOrDefaultAsync();
        }

        public async Task<(bool Success, string ErrorMessage, bool IsConflict)> CreatePerformanceAsync(CreatePerformanceDto dto)
        {
            // 1. Időpont validáció
            if (dto.EndTime <= dto.StartTime)
            {
                return (false, "A fellépés befejezési idejének későbbinek kell lennie a kezdési időnél.", false);
            }

            // 2. Esemény és előadó létezésének ellenőrzése
            bool eventExists = await _context.Events.AnyAsync(e => e.EventId == dto.EventId);
            if (!eventExists)
            {
                return (false, "A megadott esemény nem található.", false);
            }

            bool artistExists = await _context.Artists.AnyAsync(a => a.ArtistId == dto.ArtistId);
            if (!artistExists)
            {
                return (false, "A megadott előadó nem található.", false);
            }

            // 3. Előadó időütközés ellenőrzése ezen az eseményen
            bool artistOverlap = await _context.Performances.AnyAsync(p =>
                p.EventId == dto.EventId &&
                p.ArtistId == dto.ArtistId &&
                p.StartTime < dto.EndTime &&
                dto.StartTime < p.EndTime);

            if (artistOverlap)
            {
                return (false, "Ez az előadó már fellép egy átfedő időpontban ezen az eseményen.", true);
            }

            // 4. Színpad időütközés ellenőrzése (ha a StageName meg van adva)
            if (!string.IsNullOrWhiteSpace(dto.StageName))
            {
                string stage = dto.StageName.Trim().ToLower();
                bool stageOverlap = await _context.Performances.AnyAsync(p =>
                    p.EventId == dto.EventId &&
                    p.StageName != null &&
                    p.StageName.ToLower() == stage &&
                    p.StartTime < dto.EndTime &&
                    dto.StartTime < p.EndTime);

                if (stageOverlap)
                {
                    return (false, $"A(z) '{dto.StageName.Trim()}' színpadon már van egy átfedő fellépés ebben az időpontban.", true);
                }
            }

            var performance = new Performance
            {
                EventId = dto.EventId,
                ArtistId = dto.ArtistId,
                StageName = dto.StageName?.Trim(),
                StartTime = dto.StartTime,
                EndTime = dto.EndTime
            };

            _context.Performances.Add(performance);
            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült elmenteni a fellépést.", false);
        }

        public async Task<(bool Success, string ErrorMessage, bool IsConflict)> UpdatePerformanceAsync(uint id, UpdatePerformanceDto dto)
        {
            if (dto.EndTime <= dto.StartTime)
            {
                return (false, "A fellépés befejezési idejének későbbinek kell lennie a kezdési időnél.", false);
            }

            var existing = await _context.Performances.FirstOrDefaultAsync(p => p.PerformanceId == id);
            if (existing == null)
            {
                return (false, $"Nincs fellépés a megadott azonosítóval: {id}", false);
            }

            // Előadó időütközés ellenőrzése (saját magát kizárva)
            bool artistOverlap = await _context.Performances.AnyAsync(p =>
                p.PerformanceId != id &&
                p.EventId == existing.EventId &&
                p.ArtistId == existing.ArtistId &&
                p.StartTime < dto.EndTime &&
                dto.StartTime < p.EndTime);

            if (artistOverlap)
            {
                return (false, "Ez az előadó már fellép egy átfedő időpontban ezen az eseményen.", true);
            }

            // Színpad időütközés ellenőrzése (saját magát kizárva)
            if (!string.IsNullOrWhiteSpace(dto.StageName))
            {
                string stage = dto.StageName.Trim().ToLower();
                bool stageOverlap = await _context.Performances.AnyAsync(p =>
                    p.PerformanceId != id &&
                    p.EventId == existing.EventId &&
                    p.StageName != null &&
                    p.StageName.ToLower() == stage &&
                    p.StartTime < dto.EndTime &&
                    dto.StartTime < p.EndTime);

                if (stageOverlap)
                {
                    return (false, $"A(z) '{dto.StageName.Trim()}' színpadon már van egy átfedő fellépés ebben az időpontban.", true);
                }
            }

            existing.StageName = dto.StageName?.Trim();
            existing.StartTime = dto.StartTime;
            existing.EndTime = dto.EndTime;

            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült a módosítás.", false);
        }

        public async Task<bool> DeletePerformanceAsync(uint id)
        {
            var existing = await _context.Performances.FirstOrDefaultAsync(p => p.PerformanceId == id);
            if (existing == null)
            {
                return false;
            }

            _context.Performances.Remove(existing);
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
