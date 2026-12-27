using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Models;
namespace Scene_WebAPIvegpontok.Services
{
    public class UserService
    {
        private readonly SceneContext _context;

        public UserService(SceneContext context)
        {
            _context = context;
        }

        public async Task<List<UserResponseDto>> GetAllUsersAsync()
        {
            return await _context.Users
                .Select(u => new UserResponseDto
                {
                    UserId = u.UserId,
                    Username = u.Username,
                    Email = u.Email,
                    DisplayName = u.DisplayName,
                    AvatarLevel = u.AvatarLevel,
                    CurrentXP = u.CurrentXP,
                    AvatarImageUrl = u.AvatarImageUrl,
                    Bio = u.Bio,
                    Role = u.Role,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt,
                    UpdatedAt = u.UpdatedAt
                })
                .ToListAsync();
        }

        public async Task<UserResponseDto?> GetUserByIdAsync(uint id)
        {
            return await _context.Users
                .Where(u => u.UserId == id)
                .Select(u => new UserResponseDto
                {
                    UserId = u.UserId,
                    Username = u.Username,
                    Email = u.Email,
                    DisplayName = u.DisplayName,
                    AvatarLevel = u.AvatarLevel,
                    CurrentXP = u.CurrentXP,
                    AvatarImageUrl = u.AvatarImageUrl,
                    Bio = u.Bio,
                    Role = u.Role,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt,
                    UpdatedAt = u.UpdatedAt
                })
                .FirstOrDefaultAsync();
        }

        public async Task<List<UserLeaderboardDto>> GetLeaderboardAsync(int top = 10)
        {
            if (top < 1) top = 10;
            if (top > 100) top = 100;

            return await _context.Users
                .Where(u => u.IsActive)
                .OrderByDescending(u => u.CurrentXP)
                .ThenByDescending(u => u.AvatarLevel)
                .Take(top)
                .Select(u => new UserLeaderboardDto
                {
                    UserId = u.UserId,
                    Username = u.Username,
                    DisplayName = u.DisplayName,
                    AvatarLevel = u.AvatarLevel,
                    CurrentXP = u.CurrentXP,
                    AvatarImageUrl = u.AvatarImageUrl
                })
                .ToListAsync();
        }

        public async Task<(bool Success, string ErrorMessage, bool IsConflict)> CreateUserAsync(CreateUserDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            {
                return (false, "A felhasználónév, e-mail és jelszó megadása kötelező.", false);
            }

            string normalizedUsername = dto.Username.Trim().ToLower();
            string normalizedEmail = dto.Email.Trim().ToLower();

            bool usernameExists = await _context.Users.AnyAsync(u => u.Username.ToLower() == normalizedUsername);
            if (usernameExists)
            {
                return (false, "Ez a felhasználónév már foglalt.", true);
            }

            bool emailExists = await _context.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail);
            if (emailExists)
            {
                return (false, "Ez az e-mail cím már regisztrálva van.", true);
            }

            var now = DateTime.UtcNow;
            var user = new User
            {
                Username = dto.Username.Trim(),
                Email = dto.Email.Trim(),
                // Ha más hash-előt használtok az AuthService-ben, cseréld le arra!
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                DisplayName = dto.DisplayName?.Trim(),
                AvatarImageUrl = dto.AvatarImageUrl,
                Bio = dto.Bio,
                Role = dto.Role,
                AvatarLevel = 1,
                CurrentXP = 0,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            };

            _context.Users.Add(user);
            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült elmenteni a felhasználót.", false);
        }

        public async Task<(bool Success, string ErrorMessage, bool IsNotFound, bool IsConflict)> UpdateUserAsync(uint id, UpdateUserDto dto, bool isAdmin)
        {
            var existing = await _context.Users.FirstOrDefaultAsync(u => u.UserId == id);
            if (existing == null)
            {
                return (false, $"Nincs felhasználó a megadott azonosítóval: {id}", true, false);
            }

            // E-mail ütközés ellenőrzése (saját magát kizárva)
            if (!string.IsNullOrWhiteSpace(dto.Email))
            {
                string normalizedEmail = dto.Email.Trim().ToLower();
                bool emailTaken = await _context.Users
                    .AnyAsync(u => u.UserId != id && u.Email.ToLower() == normalizedEmail);
                if (emailTaken)
                {
                    return (false, "Ez az e-mail cím már használatban van egy másik felhasználónál.", false, true);
                }
                existing.Email = dto.Email.Trim();
            }

            // Alap profiladatok (User és Admin is módosíthatja)
            existing.DisplayName = dto.DisplayName?.Trim();
            existing.AvatarImageUrl = dto.AvatarImageUrl;
            existing.Bio = dto.Bio;

            // Érzékeny / jogosultsági mezők (CSAK Admin módosíthatja - Privilege Escalation védelem)
            if (isAdmin)
            {
                existing.AvatarLevel = dto.AvatarLevel;
                existing.CurrentXP = dto.CurrentXP;
                existing.Role = dto.Role;
                existing.IsActive = dto.IsActive;
            }

            existing.UpdatedAt = DateTime.UtcNow;

            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, saved ? string.Empty : "Nem sikerült a módosítás.", false, false);
        }

        public async Task<bool> DeleteUserAsync(uint id)
        {
            var existing = await _context.Users.FirstOrDefaultAsync(u => u.UserId == id);
            if (existing == null) return false;

            _context.Users.Remove(existing);
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
