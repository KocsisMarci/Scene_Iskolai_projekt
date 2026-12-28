using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Scene_WebAPIvegpontok.DTOs;
using Scene_WebAPIvegpontok.Services;
using System;
using System.Threading.Tasks;

namespace Scene_WebAPIvegpontok.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ImageModerationController : ControllerBase
    {
        private readonly ImageModerationService _imageModerationService;

        public ImageModerationController(ImageModerationService imageModerationService)
        {
            _imageModerationService = imageModerationService;
        }

        // POST: api/ImageModeration/check
        [HttpPost("check")]
        [RequestSizeLimit(10 * 1024 * 1024)] // 10 MB
        public async Task<IActionResult> CheckImage(IFormFile file)
        {
            try
            {
                var (siker, result, errorMessage, isBadRequest) = await _imageModerationService.ModerateImageAsync(file);

                if (isBadRequest)
                {
                    return BadRequest(errorMessage);
                }

                if (!siker || result == null)
                {
                    return StatusCode(StatusCodes.Status502BadGateway, errorMessage);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, $"Hiba a képellenőrzés során: {ex.Message}");
            }
        }
    }
}
