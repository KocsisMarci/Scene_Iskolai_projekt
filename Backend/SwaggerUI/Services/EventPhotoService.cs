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

        public async Task<bool> CreateEventPhotoAsync(CreateEventPhotoDto dto)
        {
            var eventPhoto = new EventPhoto
            {
                UserId = dto.UserId,
                EventId = dto.EventId,
                ImageUrl = dto.ImageUrl,
                XPAwarded = 0,
                Status = "Pending",
                UploadedAt = DateTime.UtcNow
            };

            _context.EventPhotos.Add(eventPhoto);
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> UpdateEventPhotoAsync(uint id, UpdateEventPhotoDto dto)
        {
            var existingPhoto = await _context.EventPhotos.FirstOrDefaultAsync(p => p.PhotoId == id);
            if (existingPhoto == null)
            {
                return false;
            }

            existingPhoto.XPAwarded = dto.XPAwarded;
            existingPhoto.Status = dto.Status;

            return await _context.SaveChangesAsync() > 0;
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
