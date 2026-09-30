namespace Bluewater.Infra.Services.Abstractions;

public interface IImageProcessingService
{
    /// <summary>True when the stream holds a photo format the gallery accepts (JPEG, PNG, HEIC, WebP).</summary>
    bool IsSupportedImage(Stream content);

    /// <summary>
    /// Produces the watermarked display image and the square thumbnail (both metadata-stripped JPEGs)
    /// and reads the EXIF capture date, which is returned as the camera's wall-clock time.
    /// </summary>
    ProcessedPhoto Process(Stream original, Stream? watermarkPng);
}

public record ProcessedPhoto(byte[] Display, byte[] Thumbnail, DateTime? TakenAt);
