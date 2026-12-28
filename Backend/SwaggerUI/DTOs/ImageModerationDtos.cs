using System.Collections.Generic;

namespace Scene_WebAPIvegpontok.DTOs
{
    public class ImageModerationDtos
    {
        public bool IsSafe { get; set; }
        public bool Flagged { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<string> FlaggedCategories { get; set; } = new();
        public Dictionary<string, double> CategoryScores { get; set; } = new();
    }
}
