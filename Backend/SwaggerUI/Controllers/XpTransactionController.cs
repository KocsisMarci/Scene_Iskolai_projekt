using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static Scene_WebAPIvegpontok.DTOs.XpTransactionDtos;

namespace Scene_WebAPIvegpontok.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class XpTransactionController : ControllerBase
    {
        private readonly XpTransactionService _xpTransactionService;

        public XpTransactionController(XpTransactionService xpTransactionService)
        {
            _xpTransactionService = xpTransactionService;
        }

        // GET: api/XpTransaction
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllXpTransactions()
        {
            try
            {
                List<XpTransactionResponseDto> list = await _xpTransactionService.GetAllXpTransactionsAsync();
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az XP tranzakciók lekérése során: {ex.Message}");
            }
        }

        [HttpGet("my")]
        [Authorize]
        public async Task<IActionResult> GetMyXpTransactions()
        {
            try
            {
                uint currentUserId = this.GetCurrentUserId();
                List<XpTransactionResponseDto> list = await _xpTransactionService.GetXpTransactionsByUserIdAsync(currentUserId);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a saját XP előzmények lekérése során: {ex.Message}");
            }
        }

        // GET: api/XpTransaction/user/1 (Csak Admin)
        [HttpGet("user/{userId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetXpTransactionsByUserId(uint userId)
        {
            try
            {
                List<XpTransactionResponseDto> list = await _xpTransactionService.GetXpTransactionsByUserIdAsync(userId);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a felhasználó XP előzményeinek lekérése során: {ex.Message}");
            }
        }

        // GET: api/XpTransaction/GetById/1 (Admin bármelyiket, sima User csak a sajátját)
        [HttpGet("GetById/{id}")]
        [Authorize]
        public async Task<IActionResult> GetXpTransactionById(uint id)
        {
            try
            {
                XpTransactionResponseDto? dto = await _xpTransactionService.GetXpTransactionByIdAsync(id);
                if (dto == null)
                {
                    return NotFound($"Nincs XP tranzakció a megadott azonosítóval: {id}");
                }

                uint currentUserId = this.GetCurrentUserId();
                bool isAdmin = this.IsAdmin();

                if (!isAdmin && dto.UserId != currentUserId)
                {
                    return StatusCode(StatusCodes.Status403Forbidden, "Nincs jogosultságod más felhasználó XP tranzakciójának megtekintésére.");
                }

                return Ok(dto);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kérés teljesítése közben: {ex.Message}");
            }
        }

        // POST: api/XpTransaction (Csak Admin)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PostXpTransaction([FromBody] CreateXpTransactionDto dto)
        {
            try
            {
                var (siker, errorMessage, isNotFound) = await _xpTransactionService.CreateXpTransactionAsync(dto);
                if (siker)
                {
                    return Ok("Az XP tranzakció sikeresen létrejött.");
                }
                if (isNotFound)
                {
                    return NotFound(errorMessage);
                }
                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az XP tranzakció létrehozása során: {ex.Message}");
            }
        }

        // PUT: api/XpTransaction/1 (Csak Admin)
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PutXpTransaction(uint id, [FromBody] UpdateXpTransactionDto dto)
        {
            try
            {
                var (siker, errorMessage, isNotFound) = await _xpTransactionService.UpdateXpTransactionAsync(id, dto);
                if (siker)
                {
                    return Ok("Az XP tranzakció adatai frissültek.");
                }
                if (isNotFound)
                {
                    return NotFound(errorMessage);
                }
                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a módosítás során: {ex.Message}");
            }
        }

        // DELETE: api/XpTransaction/1 (Csak Admin)
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteXpTransaction(uint id)
        {
            try
            {
                bool siker = await _xpTransactionService.DeleteXpTransactionAsync(id);
                if (siker)
                {
                    return Ok("Az XP tranzakció sikeresen törölve lett.");
                }
                return NotFound($"Nincs XP tranzakció a megadott azonosítóval: {id}");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a törlés során: {ex.Message}");
            }
        }
    }
}
