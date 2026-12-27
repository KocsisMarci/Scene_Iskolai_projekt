using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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
    public class VendorController : ControllerBase
    {
        private readonly VendorService _vendorService;

        public VendorController(VendorService vendorService)
        {
            _vendorService = vendorService;
        }

        // GET: api/Vendor
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllVendors()
        {
            try
            {
                List<VendorResponseDto> list = await _vendorService.GetAllVendorsAsync();
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az árusok lekérése során: {ex.Message}");
            }
        }

        [HttpGet("type/{vendorType}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetVendorsByType(string vendorType)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(vendorType))
                {
                    return BadRequest("A típus megadása kötelező.");
                }

                List<VendorResponseDto> list = await _vendorService.GetVendorsByTypeAsync(vendorType);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az árusok szűrése során: {ex.Message}");
            }
        }

        [HttpGet("search")]
        [AllowAnonymous]
        public async Task<IActionResult> SearchVendors([FromQuery] string query)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(query))
                {
                    return BadRequest("A keresési kifejezés nem lehet üres.");
                }

                List<VendorResponseDto> list = await _vendorService.SearchVendorsAsync(query);
                return Ok(list);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az árusok keresése során: {ex.Message}");
            }
        }

        // GET: api/Vendor/GetById/1
        [HttpGet("GetById/{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetVendorById(uint id)
        {
            try
            {
                VendorResponseDto? dto = await _vendorService.GetVendorByIdAsync(id);
                if (dto != null)
                {
                    return Ok(dto);
                }
                return NotFound($"Nincs árus a megadott azonosítóval: {id}");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a kérés teljesítése közben: {ex.Message}");
            }
        }

        // POST: api/Vendor
        [HttpPost]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> PostVendor([FromBody] CreateVendorDto dto)
        {
            try
            {
                var (siker, errorMessage, isConflict) = await _vendorService.CreateVendorAsync(dto);
                if (siker)
                {
                    return Ok("Az árus/szolgáltató sikeresen létrejött.");
                }
                if (isConflict)
                {
                    return Conflict(errorMessage);
                }
                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba az árus létrehozása során: {ex.Message}");
            }
        }

        // PUT: api/Vendor/1
        [HttpPut("{id}")]
        [Authorize(Roles = "Organizer,Admin")]
        public async Task<IActionResult> PutVendor(uint id, [FromBody] UpdateVendorDto dto)
        {
            try
            {
                var (siker, errorMessage, isNotFound, isConflict) = await _vendorService.UpdateVendorAsync(id, dto);
                if (siker)
                {
                    return Ok("Az árus adatai frissültek.");
                }
                if (isNotFound)
                {
                    return NotFound(errorMessage);
                }
                if (isConflict)
                {
                    return Conflict(errorMessage);
                }
                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a módosítás során: {ex.Message}");
            }
        }

        // DELETE: api/Vendor/1
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteVendor(uint id)
        {
            try
            {
                var (siker, errorMessage, isNotFound, isConflict) = await _vendorService.DeleteVendorAsync(id);
                if (siker)
                {
                    return Ok("Az árus sikeresen törölve lett.");
                }
                if (isNotFound)
                {
                    return NotFound(errorMessage);
                }
                if (isConflict)
                {
                    return Conflict(errorMessage);
                }
                return BadRequest(errorMessage);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a törlés során: {ex.Message}");
            }
        }
    }
}
