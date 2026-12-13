using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using BCrypt.Net;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Models;

namespace Scene_WebAPIvegpontok.Services
{
    public class ArtistService
    {
        private readonly SceneContext _context;

        public ArtistService(SceneContext context)
        {
            _context = context;
        }

        public async Task<List<ArtistResponseDto>> GetAllArtists()
        {
            return await _context.Artists
                .Select(a => new ArtistResponseDto
                {
                    ArtistId = a.ArtistId,
                    Name = a.Name,
                    Bio = a.Bio,
                    ImageUrl = a.ImageUrl,
                    SocialLinks = a.SocialLinks,
                    Genre = a.Genre
                })
                .ToListAsync();
        }

        public async Task<ArtistResponseDto?> GetArtistById(uint id)
        {
            return await _context.Artists
                .Where(a => a.ArtistId == id)
                .Select(a => new ArtistResponseDto
                {
                    ArtistId = a.ArtistId,
                    Name = a.Name,
                    Bio = a.Bio,
                    ImageUrl = a.ImageUrl,
                    SocialLinks = a.SocialLinks,
                    Genre = a.Genre
                })
                .FirstOrDefaultAsync();
        }

        public async Task<bool> CreateArtist(CreateArtistDto dto)
        {
            var artist = new Artist
            {
                Name = dto.Name,
                Bio = dto.Bio,
                ImageUrl = dto.ImageUrl,
                SocialLinks = dto.SocialLinks,
                Genre = dto.Genre
            };

            _context.Artists.Add(artist);
            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> UpdateArtist(uint id, UpdateArtistDto dto)
        {
            var existing = await _context.Artists.FirstOrDefaultAsync(a => a.ArtistId == id);
            if (existing == null) return false;

            existing.Name = dto.Name;
            existing.Bio = dto.Bio;
            existing.ImageUrl = dto.ImageUrl;
            existing.SocialLinks = dto.SocialLinks;
            existing.Genre = dto.Genre;

            return await _context.SaveChangesAsync() > 0;
        }

        public async Task<bool> DeleteArtist(uint id)
        {
            var existing = await _context.Artists.FirstOrDefaultAsync(a => a.ArtistId == id);
            if (existing == null) return false;

            _context.Artists.Remove(existing);
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
