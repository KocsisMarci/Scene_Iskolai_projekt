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
    public class AuthService
    {
        private readonly SceneContext _context;
        private readonly IConfiguration _configuration;

        public AuthService(SceneContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public async Task<(bool Success, string ErrorMessage)> Register(CreateUserDto dto)
        {
            if (await _context.Users.AnyAsync(u => u.Username == dto.Username))
            {
                return (false, "A megadott felhasználónév már foglalt.");
            }

            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
            {
                return (false, "A megadott e-mail cím már regisztrálva van.");
            }

            var now = DateTime.UtcNow;
            var user = new User
            {
                Username = dto.Username,
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                DisplayName = dto.DisplayName,
                AvatarImageUrl = dto.AvatarImageUrl,
                Bio = dto.Bio,
                Role = string.IsNullOrEmpty(dto.Role) ? "User" : dto.Role,
                AvatarLevel = 1,
                CurrentXP = 0,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            };

            _context.Users.Add(user);
            bool saved = await _context.SaveChangesAsync() > 0;
            return (saved, string.Empty);
        }

        public async Task<(TokenResponseDto? Tokens, string ErrorMessage)> Login(LoginDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u =>
                u.Username == dto.UsernameOrEmail || u.Email == dto.UsernameOrEmail);

            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                return (null, "Érvénytelen felhasználónév/e-mail vagy jelszó.");
            }

            if (!user.IsActive)
            {
                return (null, "Ez a fiók fel van függesztve.");
            }

            var tokens = await GenerateTokensForUser(user);
            return (tokens, string.Empty);
        }

        public async Task<TokenResponseDto> GenerateTokensForUser(User user)
        {
            var jwtSettings = _configuration.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var expiresAt = DateTime.UtcNow.AddMinutes(double.Parse(jwtSettings["DurationInMinutes"] ?? "60"));

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: expiresAt,
                signingCredentials: creds
            );

            var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
            var refreshToken = await GenerateAndSaveRefreshToken(user.UserId);

            return new TokenResponseDto
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                AccessTokenExpiresAt = expiresAt,
                Username = user.Username,
                Role = user.Role
            };
        }

        private async Task<string> GenerateAndSaveRefreshToken(uint userId)
        {
            var randomNumber = new byte[64];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);

            var token = Convert.ToBase64String(randomNumber);

            var refreshToken = new RefreshToken
            {
                UserId = userId,
                Token = token,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                IsRevoked = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.RefreshTokens.Add(refreshToken);
            await _context.SaveChangesAsync();

            return token;
        }

        public async Task<(TokenResponseDto? Tokens, string ErrorMessage)> RefreshAccessToken(string token)
        {
            var storedToken = await _context.RefreshTokens
                .FirstOrDefaultAsync(r => r.Token == token && !r.IsRevoked);

            if (storedToken == null || storedToken.ExpiresAt <= DateTime.UtcNow)
            {
                return (null, "Érvénytelen vagy lejárt Refresh Token.");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == storedToken.UserId);
            if (user == null || !user.IsActive)
            {
                return (null, "A felhasználó nem található vagy inaktív.");
            }

            storedToken.IsRevoked = true;
            await _context.SaveChangesAsync();

            var tokens = await GenerateTokensForUser(user);
            return (tokens, string.Empty);
        }

        public async Task<bool> RevokeRefreshToken(string token)
        {
            var storedToken = await _context.RefreshTokens.FirstOrDefaultAsync(r => r.Token == token);
            if (storedToken == null) return false;

            storedToken.IsRevoked = true;
            return await _context.SaveChangesAsync() > 0;
        }
    }
}