using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Tesseract;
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
        private readonly string? _sightengineUser;
        private readonly string? _sightengineSecret;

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
            _sightengineUser = configuration["Sightengine:ApiUser"];
            _sightengineSecret = configuration["Sightengine:ApiSecret"];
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
            string? extractedText = null;
            using (var engine = new TesseractEngine(@"./tessdata", "eng+hun", EngineMode.Default))
            using (var img = Pix.LoadFromMemory(fileBytes))
            using (var page = engine.Process(img))
            {
                extractedText = page.GetText()?.Trim();
                Console.WriteLine($"[OCR]: '{extractedText}'");
            }

            var inputItems = new List<object>
            {
                new { type = "image_url", image_url = new { url = dataUrl } }
            };

            if (!string.IsNullOrWhiteSpace(extractedText))
            {
                inputItems.Add(new { type = "text", text = extractedText });
            }

            var requestBody = new
            {
                model = "omni-moderation-latest",
                input = inputItems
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

            var customThresholds = new Dictionary<string, double>
            {
                ["sexual"] = 0.30,
                ["violence"] = 0.25,
                ["violence/graphic"] = 0.15,
                ["self-harm"] = 0.10,
                ["self-harm/intent"] = 0.08,
                ["self-harm/instructions"] = 0.10,
                ["illicit"] = 0.25,
                ["illicit/violent"] = 0.15,
                // Újak a sértő / fenyegető szövegekhez:
                ["harassment"] = 0.25,
                ["harassment/threatening"] = 0.15,
                ["hate"] = 0.25,
                ["hate/threatening"] = 0.15
            };

            var customFlaggedCategories = new List<string>(flaggedCategories);

            foreach (var (category, threshold) in customThresholds)
            {
                if (categoryScores.TryGetValue(category, out double score) && score >= threshold)
                {
                    if (!customFlaggedCategories.Contains(category))
                    {
                        customFlaggedCategories.Add(category);
                    }
                }
            }

            // Sightengine kiegészítő ellenőrzés (fegyver, kés, drog, gyógyszer, félmeztelenség)
            var (seFlagged, seScores) = await CheckSightengineAsync(fileBytes, file.FileName, normalizedMime);

            foreach (var kv in seScores)
            {
                categoryScores[kv.Key] = kv.Value;
            }
            foreach (var cat in seFlagged)
            {
                if (!customFlaggedCategories.Contains(cat))
                {
                    customFlaggedCategories.Add(cat);
                }
            }

            bool isUnsafe = flagged || customFlaggedCategories.Count > 0;

            var resultDto = new ImageModerationResultDto
            {
                IsSafe = !isUnsafe,
                Flagged = isUnsafe,
                FlaggedCategories = customFlaggedCategories,
                CategoryScores = categoryScores,
                Message = isUnsafe
                    ? $"A kép nem megfelelő tartalmat tartalmaz ({string.Join(", ", customFlaggedCategories)})."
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

        private async Task<(List<string> Flagged, Dictionary<string, double> Scores)> CheckSightengineAsync(
    byte[] fileBytes, string fileName, string mimeType)
        {
            var flagged = new List<string>();
            var scores = new Dictionary<string, double>();

            if (string.IsNullOrWhiteSpace(_sightengineUser) || string.IsNullOrWhiteSpace(_sightengineSecret))
            {
                return (flagged, scores);
            }

            using var form = new MultipartFormDataContent();
            var fileContent = new ByteArrayContent(fileBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(mimeType);

            form.Add(fileContent, "media", fileName);
            form.Add(new StringContent("nudity-2.1,weapon,recreational_drug,medical"), "models");
            form.Add(new StringContent(_sightengineUser), "api_user");
            form.Add(new StringContent(_sightengineSecret), "api_secret");

            using HttpResponseMessage response = await _httpClient.PostAsync("https://api.sightengine.com/1.0/check.json", form);
            if (!response.IsSuccessStatusCode)
            {
                return (flagged, scores);
            }

            string json = await response.Content.ReadAsStringAsync();
            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;

            // Fegyverek (lőfegyver és kés)
            if (root.TryGetProperty("weapon", out JsonElement weaponEl) &&
                weaponEl.TryGetProperty("classes", out JsonElement wClasses))
            {
                if (wClasses.TryGetProperty("firearm", out JsonElement firearmEl) && firearmEl.TryGetDouble(out double firearm))
                {
                    scores["sightengine:firearm"] = Math.Round(firearm, 4);
                    if (firearm >= 0.40) flagged.Add("sightengine:firearm");
                }
                if (wClasses.TryGetProperty("knife", out JsonElement knifeEl) && knifeEl.TryGetDouble(out double knife))
                {
                    scores["sightengine:knife"] = Math.Round(knife, 4);
                    if (knife >= 0.40) flagged.Add("sightengine:knife");
                }
            }

            // Drogok (fű, illegális szerek)
            if (root.TryGetProperty("recreational_drug", out JsonElement drugEl) &&
                drugEl.TryGetProperty("prob", out JsonElement drugProbEl) &&
                drugProbEl.TryGetDouble(out double drugProb))
            {
                scores["sightengine:recreational_drug"] = Math.Round(drugProb, 4);
                if (drugProb >= 0.40) flagged.Add("sightengine:recreational_drug");
            }

            // Gyógyszerek / tabletták (nem kerül plusz műveletbe a recreational_drug mellett)
            if (root.TryGetProperty("medical", out JsonElement medEl) &&
                medEl.TryGetProperty("prob", out JsonElement medProbEl) &&
                medProbEl.TryGetDouble(out double medProb))
            {
                scores["sightengine:medical"] = Math.Round(medProb, 4);
                if (medProb >= 0.40) flagged.Add("sightengine:medical");
            }

            // Meztelenség / félmeztelenség
            if (root.TryGetProperty("nudity", out JsonElement nudityEl))
            {
                var nudityThresholds = new Dictionary<string, double>
                {
                    ["sexual_activity"] = 0.30,
                    ["sexual_display"] = 0.30,
                    ["erotica"] = 0.35,
                    ["very_suggestive"] = 0.50
                };

                foreach (var (key, threshold) in nudityThresholds)
                {
                    if (nudityEl.TryGetProperty(key, out JsonElement val) && val.TryGetDouble(out double score))
                    {
                        scores[$"sightengine:{key}"] = Math.Round(score, 4);
                        if (score >= threshold) flagged.Add($"sightengine:{key}");
                    }
                }
            }

            return (flagged, scores);
        }
    }
}
