using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Scene_WebAPIvegpontok.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Alapértelmezetten minden végpont védett
    public class UserController : ControllerBase
    {
        private readonly UserService _userService;

        public UserController(UserService userService)
        {
            _userService = userService;
        }

        // GET: api/User (Csak Admin kérheti le az összes felhasználót)
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllUsers()
        {
            try
            {
                List<UserResponseDto> list = await _userService.GetAllUsersAsync();
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a felhasználók lekérése során: {ex.Message}");
            }
        }

        // GET: api/User/me (Bejelentkezett felhasználó saját profilja ID megadása nélkül)
        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetMyProfile()
        {
            try
            {
                uint currentUserId = this.GetCurrentUserId();
                UserResponseDto? dto = await _userService.GetUserByIdAsync(currentUserId);
                if (dto != null) return Ok(dto);
                return NotFound("A felhasználói profil nem található.");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a profil lekérése során: {ex.Message}");
            }
        }

        // GET: api/User/leaderboard?top=10 (Nyilvános XP ranglista érzékeny adatok nélkül)
        [HttpGet("leaderboard")]
        [AllowAnonymous]
        public async Task<IActionResult> GetLeaderboard([FromQuery] int top = 10)
        {
            try
            {
                List<UserLeaderboardDto> leaderboard = await _userService.GetLeaderboardAsync(top);
                return Ok(leaderboard);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a ranglista lekérése során: {ex.Message}");
            }
        }

        // GET: api/User/GetById/1 (Admin bárkit lekérhet, sima User csak magát)
        [HttpGet("GetById/{id}")]
        [Authorize]
        public async Task<IActionResult> GetUserById(uint id)
        {
            try
            {
                uint currentUserId = this.GetCurrentUserId();
                bool isAdmin = this.IsAdmin();

                if (!isAdmin && id != currentUserId)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "Nincs jogosultságod más felhasználó adatainak megtekintésére.");
                }

                UserResponseDto? dto = await _userService.GetUserByIdAsync(id);
                if (dto != null) return Ok(dto);
                return NotFound($"Nincs felhasználó a megadott azonosítóval: {id}");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kérés teljesítése közben: {ex.Message}");
            }
        }

        // POST: api/User (Csak Admin hozhat létre közvetlenül felhasználót)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PostUser([FromBody] CreateUserDto dto)
        {
            try
            {
                var (siker, errorMessage, isConflict) = await _userService.CreateUserAsync(dto);
                if (siker) return Ok("A felhasználó sikeresen létrejött.");
                if (isConflict) return Conflict(errorMessage);
                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a felhasználó létrehozása során: {ex.Message}");
            }
        }

        // PUT: api/User/1 (Sima User csak a saját alap adatait módosíthatja, Admin mindent)
        [HttpPut("{id}")]
        [Authorize]
        public async Task<IActionResult> PutUser(uint id, [FromBody] UpdateUserDto dto)
        {
            try
            {
                uint currentUserId = this.GetCurrentUserId();
                bool isAdmin = this.IsAdmin();

                if (!isAdmin && id != currentUserId)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "Nincs jogosultságod más felhasználó adatainak módosítására.");
                }

                var (siker, errorMessage, isNotFound, isConflict) = await _userService.UpdateUserAsync(id, dto, isAdmin);
                if (siker) return Ok("A felhasználó adatai frissültek.");
                if (isNotFound) return NotFound(errorMessage);
                if (isConflict) return Conflict(errorMessage);
                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a módosítás során: {ex.Message}");
            }
        }

        // DELETE: api/User/1 (Csak Admin törölhet felhasználót)
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(uint id)
        {
            try
            {
                bool siker = await _userService.DeleteUserAsync(id);
                if (siker) return Ok("A felhasználó sikeresen törölve lett.");
                return NotFound($"Nincs felhasználó a megadott azonosítóval: {id}");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a törlés során: {ex.Message}");
            }
        }
    }
}