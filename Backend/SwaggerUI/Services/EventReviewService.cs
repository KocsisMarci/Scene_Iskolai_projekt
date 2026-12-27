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

        public async Task<bool> CreateEventReviewAsync(CreateEventReviewDto dto)
        {
            var review = new EventReview
            {
                EventId = dto.EventId,
                UserId = dto.UserId,
                Rating = dto.Rating,
                Comment = dto.Comment,
                CreatedAt = DateTime.UtcNow
            };

            _context.EventReviews.Add(review);
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> UpdateEventReviewAsync(uint id, UpdateEventReviewDto dto)
        {
            var existingReview = await _context.EventReviews.FirstOrDefaultAsync(r => r.ReviewId == id);
            if (existingReview == null)
            {
                return false;
            }

            existingReview.Rating = dto.Rating;
            existingReview.Comment = dto.Comment;

            return await _context.SaveChangesAsync() > 0;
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
