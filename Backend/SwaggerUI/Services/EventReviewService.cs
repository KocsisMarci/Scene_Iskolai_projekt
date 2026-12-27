using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Models;

namespace Scene_WebAPIvegpontok.Services
{
    public class EventReviewService
    {
        private readonly SceneContext _context;

        public EventReviewService(SceneContext context)
        {
            _context = context;
        }

        public async Task<List<EventReviewResponseDto>> GetAllEventReviewsAsync()
        {
            return await _context.EventReviews
                .Include(r => r.User)
                .Include(r => r.Event)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new EventReviewResponseDto
                {
                    ReviewId = r.ReviewId,
                    EventId = r.EventId,
                    EventName = r.Event != null ? r.Event.Name : null,
                    UserId = r.UserId,
                    Username = r.User != null ? r.User.Username : null,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<List<EventReviewResponseDto>> GetReviewsByEventIdAsync(uint eventId)
        {
            return await _context.EventReviews
                .Include(r => r.User)
                .Include(r => r.Event)
                .Where(r => r.EventId == eventId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new EventReviewResponseDto
                {
                    ReviewId = r.ReviewId,
                    EventId = r.EventId,
                    EventName = r.Event != null ? r.Event.Name : null,
                    UserId = r.UserId,
                    Username = r.User != null ? r.User.Username : null,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<EventReviewSummaryDto> GetEventReviewSummaryAsync(uint eventId)
        {
            var ratings = await _context.EventReviews
                .Where(r => r.EventId == eventId)
                .Select(r => (double)r.Rating)
                .ToListAsync();

            return new EventReviewSummaryDto
            {
                EventId = eventId,
                ReviewCount = ratings.Count,
                AverageRating = ratings.Count > 0 ? Math.Round(ratings.Average(), 2) : 0
            };
        }

        public async Task<List<EventReviewResponseDto>> GetReviewsByUserIdAsync(uint userId)
        {
            return await _context.EventReviews
                .Include(r => r.User)
                .Include(r => r.Event)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new EventReviewResponseDto
                {
                    ReviewId = r.ReviewId,
                    EventId = r.EventId,
                    EventName = r.Event != null ? r.Event.Name : null,
                    UserId = r.UserId,
                    Username = r.User != null ? r.User.Username : null,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<EventReviewResponseDto?> GetEventReviewByIdAsync(uint id)
        {
            return await _context.EventReviews
                .Include(r => r.User)
                .Include(r => r.Event)
                .Where(r => r.ReviewId == id)
                .Select(r => new EventReviewResponseDto
                {
                    ReviewId = r.ReviewId,
                    EventId = r.EventId,
                    EventName = r.Event != null ? r.Event.Name : null,
                    UserId = r.UserId,
                    Username = r.User != null ? r.User.Username : null,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedAt = r.CreatedAt
                })
                .FirstOrDefaultAsync();
        }

        public async Task<(bool Success, string ErrorMessage, bool IsDuplicate)> CreateEventReviewAsync(uint userId, CreateEventReviewDto dto)
        {
            // 1. Értékelés tartomány ellenőrzése
            if (dto.Rating < 1 || dto.Rating > 5)
            {
                return (false, "Az értékelésnek 1 és 5 közötti számnak kell lennie.", false);
            }

            // 2. Esemény létezésének ellenőrzése
            bool eventExists = await _context.Events.AnyAsync(e => e.EventId == dto.EventId);
            if (!eventExists)
            {
                return (false, "A megadott esemény nem található.", false);
            }

            // 3. Duplikált értékelés megelőzése
            bool alreadyReviewed = await _context.EventReviews.AnyAsync(r => r.UserId == userId && r.EventId == dto.EventId);
            if (alreadyReviewed)
            {
                return (false, "Ezt az eseményt már értékelted korábban!", true);
            }

            var review = new EventReview
            {
                EventId = dto.EventId,
                UserId = userId,
                Rating = dto.Rating,
                Comment = dto.Comment,
                CreatedAt = DateTime.UtcNow
            };

            _context.EventReviews.Add(review);
            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült elmenteni az értékelést.", false);
        }

        public async Task<(bool Success, string ErrorMessage)> UpdateEventReviewAsync(uint id, UpdateEventReviewDto dto)
        {
            if (dto.Rating < 1 || dto.Rating > 5)
            {
                return (false, "Az értékelésnek 1 és 5 közötti számnak kell lennie.");
            }

            var existingReview = await _context.EventReviews.FirstOrDefaultAsync(r => r.ReviewId == id);
            if (existingReview == null)
            {
                return (false, $"Nincs értékelés a megadott azonosítóval: {id}");
            }

            existingReview.Rating = dto.Rating;
            existingReview.Comment = dto.Comment;

            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült a módosítás.");
        }

        public async Task<bool> DeleteEventReviewAsync(uint id)
        {
            var review = await _context.EventReviews.FirstOrDefaultAsync(r => r.ReviewId == id);
            if (review == null)
            {
                return false;
            }

            _context.EventReviews.Remove(review);
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
