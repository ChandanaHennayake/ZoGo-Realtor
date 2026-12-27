using Microsoft.AspNetCore.Http;

namespace zogo.Application.DTOs.Property.PropertyMedia;

public class UploadPropertyMediaRequest
{
    public IFormFile File { get; set; } = null!;

    public short MediaType { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsCover { get; set; }

    /// <summary>Photo group, e.g. BEDROOM, KITCHEN, OUTDOOR, or VIDEO_TOUR.</summary>
    public string? Category { get; set; }
}
