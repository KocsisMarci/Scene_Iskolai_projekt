using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Services;

namespace Scene_WebAPIvegpontok.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _authService;

        public AuthController(AuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] CreateUserDto dto)
        {
            var (siker, errorMessage) = await _authService.Register(dto);
            if (!siker)
            {
                return BadRequest(errorMessage);
            }
            return Ok("Sikeres regisztráció.");
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var (result, errorMessage) = await _authService.Login(dto);
            if (result == null)
            {
                return Unauthorized(errorMessage);
            }
            return Ok(result);
        }

        [HttpPost("refresh-token")]
        [AllowAnonymous]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto dto)
        {
            var (result, errorMessage) = await _authService.RefreshAccessToken(dto.RefreshToken);
            if (result == null)
            {
                return BadRequest(errorMessage);
            }
            return Ok(result);
        }

        [HttpPost("revoke-token")]
        [AllowAnonymous]
        public async Task<IActionResult> RevokeToken([FromBody] RefreshTokenRequestDto dto)
        {
            bool siker = await _authService.RevokeRefreshToken(dto.RefreshToken);
            if (!siker)
            {
                return NotFound("A megadott Refresh Token nem található.");
            }
            return Ok("A Refresh Token sikeresen vissza lett vonva.");
        }
    }
}
