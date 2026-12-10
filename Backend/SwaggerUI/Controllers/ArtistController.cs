using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Services;
using System;
using System.Collections.Generic;

namespace Scene_WebAPIvegpontok.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ArtistController : ControllerBase
    {
        private readonly ArtistService _artistService;

        public ArtistController(ArtistService artistService)
        {
            _artistService = artistService;
        }

        // Határozott névelő a műfaj elé: "a" vagy "az"
        private static string Det(string? genre, bool capital = false)
        {
            string g = string.IsNullOrWhiteSpace(genre) ? "Other" : genre;
            string article = "AEIOUaeiou".Contains(g[0]) ? "az" : "a";
            return capital ? char.ToUpper(article[0]) + article.Substring(1) : article;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllArtists()
        {
            try
            {
                List<ArtistResponseDto> list = await _artistService.GetAllArtists();
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az előadók lekérése során: {ex.Message}");
                //return StatusCode(400, new { Message = "Hiba az előadók lekérdezése során: " + ex.Message });
            }
        }

        [HttpGet("GetById/{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetArtistById(uint id)
        {
            try
            {
                ArtistResponseDto? dto = await _artistService.GetArtistById(id);
                if (dto != null) return Ok(dto);
                return NotFound($"Nincs előadó a megadott azonosítóval: {id}");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kérés teljesítése közben: {ex.Message}");
                //return StatusCode(400, new { Message = "Hiba az előadó lekérdezése során: " + ex.Message });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Organizer")]
        public async Task<IActionResult> PostArtist([FromBody] CreateArtistDto dto)
        {
            try
            {
                bool siker = await _artistService.CreateArtist(dto);
                if (siker)
                {
                    return Ok($"{Det(dto.Genre, true)} {dto.Genre} sikeresen létrejött: {dto.Name}");
                    //return StatusCode(200, new { Message = $"{Det(dto.Genre, true)} {dto.Genre} sikeresen létrejött: {dto.Name}", obj = dto });
                }
                return BadRequest($"Nem sikerült elmenteni {Det(dto.Genre)} {dto.Genre} típusú előadót: {dto.Name}");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba {Det(dto.Genre)} {dto.Genre} létrehozása során ({dto.Name}): {ex.Message}");
                //return StatusCode(400, new { Message = $"Hiba {Det(dto.Genre)} {dto.Genre} létrehozása közben ({dto.Name}): " + ex.Message, Obj = dto });
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Organizer")]
        public async Task<IActionResult> PutArtist(uint id, [FromBody] UpdateArtistDto dto)
        {
            try
            {
                bool siker = await _artistService.UpdateArtist(id, dto);
                if (siker)
                {
                    return Ok($"{Det(dto.Genre, true)} {dto.Genre} adatai frissültek: {dto.Name}");
                    //return StatusCode(200, new { Message = $"{Det(dto.Genre, true)} {dto.Genre} adatai frissültek: {dto.Name}", obj = dto });
                }

                return NotFound($"Nincs {dto.Genre} a megadott azonosítóval ({id}), vagy nem sikerült a módosítás: {dto.Name}");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba {Det(dto.Genre)} {dto.Genre} módosítása során ({dto.Name}): {ex.Message}");
                //return StatusCode(400, new { Message = $"Hiba {Det(dto.Genre)} {dto.Genre} módosítása közben ({dto.Name}): " + ex.Message, Obj = dto });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteArtist(uint id)
        {
            try
            {
                // Törlés előtt lekérjük, hogy a válaszban szerepelhessen a műfaja és a neve
                ArtistResponseDto? artist = await _artistService.GetArtistById(id);
                if (artist == null)
                {
                    return NotFound($"Nincs előadó a megadott azonosítóval: {id}");
                }

                bool siker = await _artistService.DeleteArtist(id);
                if (siker)
                {
                    return Ok($"{Det(artist.Genre, true)} {artist.Genre} sikeresen törölve lett: {artist.Name}");
                    //return StatusCode(200, new { Message = $"{Det(artist.Genre, true)} {artist.Genre} sikeresen törölve lett: {artist.Name}", obj = artist });
                }
                return NotFound($"Nincs {artist.Genre} a megadott azonosítóval: {id}");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a törlés során: {ex.Message}");
                //return StatusCode(400, new { Message = "Hiba az előadó törlése közben: " + ex.Message });
            }
        }
    }
}