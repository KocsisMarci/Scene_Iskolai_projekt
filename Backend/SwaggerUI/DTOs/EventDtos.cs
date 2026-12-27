namespace Scene_WebAPIvegpontok.DTOs
{
    // Ezt küldi a frontend új esemény létrehozásakor
    public class CreateEventDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Location { get; set; }
        public uint OrganizerId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? Category { get; set; }
        public uint? MaxCapacity { get; set; }
    }

    public class UpdateEventDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Location { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? Category { get; set; }
        public uint? MaxCapacity { get; set; }
    }

    public class EventResponseDto
    {
        public uint EventId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Location { get; set; }
        public uint OrganizerId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? Category { get; set; }
        public uint? MaxCapacity { get; set; }
        public int CurrentAttendeesCount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? CoverImageUrl { get; set; }
    }
}
