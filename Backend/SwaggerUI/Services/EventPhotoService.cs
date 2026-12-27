using Microsoft.EntityFrameworkCore;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static Scene_WebAPIvegpontok.DTOs.EventPhotoDtos;

namespace Scene_WebAPIvegpontok.Services
{
    public class EventPhotoService
    {
        private readonly SceneContext _context;

        public EventPhotoService(SceneContext context)
        {
            _context = context;
        }

        public async Task<List<EventPhotoResponseDto>> GetAllEventPhotosAsync()
        {
            return await _context.EventPhotos
                .Include(p => p.User)
                .OrderByDescending(p => p.UploadedAt)
                .Select(p => new EventPhotoResponseDto
                {
                    PhotoId = p.PhotoId,
                    UserId = p.UserId,
                    Username = p.User != null ? p.User.Username : null,
                    EventId = p.EventId,
                    ImageUrl = p.ImageUrl,
                    XPAwarded = p.XPAwarded,
                    Status = p.Status,
                    UploadedAt = p.UploadedAt
                })
                .ToListAsync();
        }

        public async Task<List<EventPhotoResponseDto>> GetApprovedPhotosByEventIdAsync(uint eventId)
        {
            return await _context.EventPhotos
                .Include(p => p.User)
                .Where(p => p.EventId == eventId && p.Status == "Approved")
                .OrderByDescending(p => p.UploadedAt)
                .Select(p => new EventPhotoResponseDto
                {
                    PhotoId = p.PhotoId,
                    UserId = p.UserId,
                    Username = p.User != null ? p.User.Username : null,
                    EventId = p.EventId,
                    ImageUrl = p.ImageUrl,
                    XPAwarded = p.XPAwarded,
                    Status = p.Status,
                    UploadedAt = p.UploadedAt
                })
                .ToListAsync();
        }

        public async Task<List<EventPhotoResponseDto>> GetPhotosByUserIdAsync(uint userId)
        {
            return await _context.EventPhotos
                .Include(p => p.User)
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.UploadedAt)
                .Select(p => new EventPhotoResponseDto
                {
                    PhotoId = p.PhotoId,
                    UserId = p.UserId,
                    Username = p.User != null ? p.User.Username : null,
                    EventId = p.EventId,
                    ImageUrl = p.ImageUrl,
                    XPAwarded = p.XPAwarded,
                    Status = p.Status,
                    UploadedAt = p.UploadedAt
                })
                .ToListAsync();
        }

        public async Task<List<EventPhotoResponseDto>> GetPendingPhotosAsync()
        {
            return await _context.EventPhotos
                .Include(p => p.User)
                .Where(p => p.Status == "Pending")
                .OrderBy(p => p.UploadedAt)
                .Select(p => new EventPhotoResponseDto
                {
                    PhotoId = p.PhotoId,
                    UserId = p.UserId,
                    Username = p.User != null ? p.User.Username : null,
                    EventId = p.EventId,
                    ImageUrl = p.ImageUrl,
                    XPAwarded = p.XPAwarded,
                    Status = p.Status,
                    UploadedAt = p.UploadedAt
                })
                .ToListAsync();
        }

        public async Task<EventPhotoResponseDto?> GetEventPhotoByIdAsync(uint id)
        {
            return await _context.EventPhotos
                .Include(p => p.User)
                .Where(p => p.PhotoId == id)
                .Select(p => new EventPhotoResponseDto
                {
                    PhotoId = p.PhotoId,
                    UserId = p.UserId,
                    Username = p.User != null ? p.User.Username : null,
                    EventId = p.EventId,
                    ImageUrl = p.ImageUrl,
                    XPAwarded = p.XPAwarded,
                    Status = p.Status,
                    UploadedAt = p.UploadedAt
                })
                .FirstOrDefaultAsync();
        }

        public async Task<uint?> GetEventOrganizerIdByPhotoIdAsync(uint photoId)
        {
            return await _context.EventPhotos
                .Where(p => p.PhotoId == photoId)
                .Join(_context.Events,
                    p => p.EventId,
                    e => e.EventId,
                    (p, e) => (uint?)e.OrganizerId)
                .FirstOrDefaultAsync();
        }

        public async Task<(bool Success, string ErrorMessage)> CreateEventPhotoAsync(uint userId, CreateEventPhotoDto dto)
        {
            bool eventExists = await _context.Events.AnyAsync(e => e.EventId == dto.EventId);
            if (!eventExists)
            {
                return (false, "A megadott esemény nem található.");
            }

            if (string.IsNullOrWhiteSpace(dto.ImageUrl))
            {
                return (false, "A kép URL-je nem lehet üres.");
            }

            var eventPhoto = new EventPhoto
            {
                UserId = userId,
                EventId = dto.EventId,
                ImageUrl = dto.ImageUrl,
                XPAwarded = 0,
                Status = "Pending",
                UploadedAt = DateTime.UtcNow
            };

            _context.EventPhotos.Add(eventPhoto);
            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült feltölteni a képet.");
        }

        public async Task<(bool Success, string ErrorMessage)> UpdateEventPhotoAsync(uint id, UpdateEventPhotoDto dto)
        {
            var existingPhoto = await _context.EventPhotos.FirstOrDefaultAsync(p => p.PhotoId == id);
            if (existingPhoto == null)
            {
                return (false, $"Nincs kép a megadott azonosítóval: {id}");
            }

            if (dto.XPAwarded < 0)
            {
                return (false, "Az XP érték nem lehet negatív.");
            }

            bool wasAlreadyApproved = existingPhoto.Status == "Approved";
            bool isNowApproved = dto.Status == "Approved";

            existingPhoto.XPAwarded = dto.XPAwarded;
            existingPhoto.Status = dto.Status;

            // Automatikus XP jóváírás (csak első jóváhagyáskor, hogy ne legyen duplázás)
            if (!wasAlreadyApproved && isNowApproved && dto.XPAwarded > 0)
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == existingPhoto.UserId);
                if (user != null)
                {
                    user.CurrentXP += (uint)dto.XPAwarded; // ha a CurrentXP is uint; ha int, akkor ide nem kell a (uint)

                    _context.XpTransactions.Add(new XpTransaction
                    {
                        UserId = user.UserId,
                        Amount = dto.XPAwarded,
                        Reason = $"Eseményfotó jóváhagyása (PhotoId: {existingPhoto.PhotoId})",
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült a módosítás.");
        }

        public async Task<bool> DeleteEventPhotoAsync(uint id)
        {
            var photo = await _context.EventPhotos.FirstOrDefaultAsync(p => p.PhotoId == id);
            if (photo == null)
            {
                return false;
            }

            _context.EventPhotos.Remove(photo);
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
