using System;

namespace Application.DTOs
{
    public class IRSequenceDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = default!;
        public string Prefix { get; set; } = default!;
        public int Padding { get; set; }
        public int NumberNext { get; set; }
        public int NumberIncrement { get; set; }
        public string Implementation { get; set; } = default!;
        public Guid? CompanyId { get; set; }
        public string? CreatedById { get; set; }
        public string? UpdateById { get; set; }
        public DateTime DateCreated { get; set; }
        public DateTime LastUpdated { get; set; }
    }
}
