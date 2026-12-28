using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Scene_WebAPIvegpontok.DTOs;

namespace Scene_WebAPIvegpontok.Services
{
    public class ImageModerationService
    {
        private readonly HttpClient _httpClient;
        private readonly string? _apiKey;

        private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB
        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };
        private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg", "image/png", "image/webp"
        };

        public ImageModerationService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _apiKey = configuration["OpenAI:ApiKey"];
        }

        public async Task<(bool Success, ImageModerationResultDto? Result, string ErrorMessage, bool IsBadRequest)> ModerateImageAsync(IFormFile? file)
        {
            // 1. Alap fájlvalidáció
            var (isValid, validationError, normalizedMime) = ValidateImageFile(file);
            if (!isValid || file == null)
            {
                return (false, null, validationError, true);
            }

            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                return (false, null, "Hiányzik az OpenAI API kulcs (OpenAI:ApiKey) a konfigurációból.", false);
            }

            // 2. Kép beolvasása és base64 kódolása
            byte[] fileBytes;
            using (var ms = new MemoryStream())
            {
                await file.CopyToAsync(ms);
                fileBytes = ms.ToArray();
            }

            string base64Image = Convert.ToBase64String(fileBytes);
            string dataUrl = $"data:{normalizedMime};base64,{base64Image}";

            // 3. OpenAI Moderation API kérés összeállítása
            var requestBody = new
            {
                model = "omni-moderation-latest",
                input = new object[]
                {
                    new
                    {
                        type = "image_url",
                        image_url = new { url = dataUrl }
                    }
                }
            };

            string jsonPayload = JsonSerializer.Serialize(requestBody);
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/moderations");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
            request.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            // 4. Külső API hívás
            using HttpResponseMessage response = await _httpClient.SendAsync(request);
            string responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return (false, null, $"A moderációs API hibát adott vissza ({(int)response.StatusCode}): {responseContent}", false);
            }

            // 5. Válasz feldolgozása
            using JsonDocument doc = JsonDocument.Parse(responseContent);
            JsonElement firstResult = doc.RootElement.GetProperty("results")[0];

            bool flagged = firstResult.GetProperty("flagged").GetBoolean();
            var flaggedCategories = new List<string>();
            var categoryScores = new Dictionary<string, double>();

            if (firstResult.TryGetProperty("categories", out JsonElement categoriesEl))
            {
                foreach (JsonProperty prop in categoriesEl.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.True)
                    {
                        flaggedCategories.Add(prop.Name);
                    }
                }
            }

            if (firstResult.TryGetProperty("category_scores", out JsonElement scoresEl))
            {
                foreach (JsonProperty prop in scoresEl.EnumerateObject())
                {
                    if (prop.Value.TryGetDouble(out double score))
                    {
                        categoryScores[prop.Name] = Math.Round(score, 4);
                    }
                }
            }

            var resultDto = new ImageModerationResultDto
            {
                IsSafe = !flagged,
                Flagged = flagged,
                FlaggedCategories = flaggedCategories,
                CategoryScores = categoryScores,
                Message = flagged
                    ? $"A kép nem megfelelő tartalmat tartalmaz ({string.Join(", ", flaggedCategories)})."
                    : "A kép átment az automatikus ellenőrzésen."
            };

            return (true, resultDto, string.Empty, false);
        }

        private static (bool IsValid, string ErrorMessage, string NormalizedMime) ValidateImageFile(IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                return (false, "Nincs feltöltött fájl, vagy a fájl üres.", string.Empty);
            }

            if (file.Length > MaxFileSizeBytes)
            {
                return (false, "A kép mérete nem haladhatja meg a 10 MB-ot.", string.Empty);
            }

            string extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
            {
                return (false, "Csak JPG, JPEG, PNG vagy WEBP formátumú képek tölthetők fel.", string.Empty);
            }

            if (string.IsNullOrWhiteSpace(file.ContentType) || !AllowedMimeTypes.Contains(file.ContentType))
            {
                return (false, "Érvénytelen fájl MIME-típus.", string.Empty);
            }

            // Magic bytes ellenőrzés (valóban kép-e a fájl)
            byte[] header = new byte[12];
            using (var stream = file.OpenReadStream())
            {
                int bytesRead = stream.Read(header, 0, header.Length);
                if (bytesRead < 4)
                {
                    return (false, "A fájl túl rövid vagy sérült.", string.Empty);
                }
            }

            bool isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
            bool isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
            bool isWebp = header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                          header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;

            if (!isJpeg && !isPng && !isWebp)
            {
                return (false, "A fájl tartalma nem felel meg egy érvényes JPG, PNG vagy WEBP képformátumnak.", string.Empty);
            }

            string normalizedMime = isJpeg ? "image/jpeg" : isPng ? "image/png" : "image/webp";
            return (true, string.Empty, normalizedMime);
        }
    }
}
