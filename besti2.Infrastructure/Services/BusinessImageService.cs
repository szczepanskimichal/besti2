using besti2.Application.Images;
using besti2.Domain.Entities;
using besti2.Domain.Enums;
using besti2.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace besti2.Infrastructure.Services;

public class BusinessImageService(AppDbContext dbContext, IImageStorage storage) : IBusinessImageService
{
    private const long MaxUploadBytes = 10 * 1024 * 1024; // enough for any phone photo

    private const int LogoMaxSize = 512; // longest side in pixels after resizing
    private const int GalleryMaxSize = 1600; // big enough for a sharp photo on any screen
    private const int MaxGalleryImages = 12;
    private const int ReviewPhotoMaxSize = 1200; // a customer's photo next to a review
    private const long MaxPixels = 50_000_000; // 50 megapixels: more than any phone camera (48 MP)

    public async Task<string?> SetLogoAsync(Guid businessId, Stream content, long length,
        CancellationToken cancellationToken = default)
    {
        var (resized, error) = await ReadAsWebpAsync(content, length, LogoMaxSize, cancellationToken);
        if (resized is null)
        {
            return error;
        }

        if (!await dbContext.Businesses.AnyAsync(b => b.Id == businessId, cancellationToken))
        {
            return "Fant ikke bedriften.";
        }

        // Our own random name; the uploaded file name is never used
        var fileName = $"{Guid.NewGuid()}.webp";
        await storage.SaveAsync(fileName, new MemoryStream(resized), cancellationToken);

        var oldLogo = await dbContext.BusinessImages
            .FirstOrDefaultAsync(i => i.BusinessId == businessId && i.Kind == ImageKind.Logo, cancellationToken);
        if (oldLogo is not null)
        {
            dbContext.BusinessImages.Remove(oldLogo);
        }

        dbContext.BusinessImages.Add(new BusinessImage
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            Kind = ImageKind.Logo,
            FileName = fileName,
            CreatedUtc = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        // Delete the old file only after the database points to the new one
        if (oldLogo is not null)
        {
            await storage.DeleteAsync(oldLogo.FileName, cancellationToken);
        }

        return null;
    }

    public async Task<string?> AddGalleryImageAsync(Guid businessId, Stream content, long length,
        CancellationToken cancellationToken = default)
    {
        var count = await dbContext.BusinessImages
            .CountAsync(i => i.BusinessId == businessId && i.Kind == ImageKind.Galleri, cancellationToken);

        if (count >= MaxGalleryImages)
        {
            return $"Galleriet kan ha maks {MaxGalleryImages} bilder. Slett et bilde først.";
        }

        var (resized, error) = await ReadAsWebpAsync(content, length, GalleryMaxSize, cancellationToken);

        if (resized is null)
        {
            return error;
        }

        if (!await dbContext.Businesses.AnyAsync(b => b.Id == businessId, cancellationToken))
        {
            return "Fant ikke bedriften.";
        }

        var fileName = $"{Guid.NewGuid()}.webp";
        await storage.SaveAsync(fileName, new MemoryStream(resized), cancellationToken);

        dbContext.BusinessImages.Add(new BusinessImage
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            Kind = ImageKind.Galleri,
            FileName = fileName,
            SortOrder = count, // new photos go last
            CreatedUtc = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return null;
    }

    public async Task<(string? FileName, string? Error)> SaveReviewPhotoAsync(Stream content, long length,
        CancellationToken cancellationToken = default)
    {
        var (resized, error) = await ReadAsWebpAsync(content, length, ReviewPhotoMaxSize, cancellationToken);
        if (resized is null)
        {
            return (null, error);
        }

        var fileName = $"{Guid.NewGuid()}.webp";
        await storage.SaveAsync(fileName, new MemoryStream(resized), cancellationToken);
        return (fileName, null);
    }

    public async Task<bool> SetCoverImageAsync(Guid businessId, Guid imageId,
        CancellationToken cancellationToken = default)
    {
        var gallery = await dbContext.BusinessImages
            .Where(i => i.BusinessId == businessId && i.Kind == ImageKind.Galleri)
            .OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedUtc)
            .ToListAsync(cancellationToken);
        var cover = gallery.FirstOrDefault(i => i.Id == imageId);
        if (cover is null)
        {
            return false;
        }

        // 0, 1, 2 … again, with the chosen photo first
        var order = 0;
        foreach (var image in gallery.Where(i => i.Id != imageId).Prepend(cover))
        {
            image.SortOrder = order++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteGalleryImageAsync(Guid businessId, Guid imageId,
        CancellationToken cancellationToken = default)
    {
        // Only this business's gallery images; anything else looks like "not found"
        var image = await dbContext.BusinessImages.FirstOrDefaultAsync(
            i => i.Id == imageId && i.BusinessId == businessId && i.Kind == ImageKind.Galleri, cancellationToken);

        if (image is null)
        {
            return false;
        }

        dbContext.BusinessImages.Remove(image);

        await dbContext.SaveChangesAsync(cancellationToken);

        // Delete the file only after the database no longer points to it
        await storage.DeleteAsync(image.FileName, cancellationToken);

        return true;
    }

    // Shared by logo, gallery and feedback screenshots: checks size and type, then resizes to WebP
    internal static async Task<(byte[]? Webp, string? Error)> ReadAsWebpAsync(
        Stream content, long length, int maxSize, CancellationToken cancellationToken)
    {
        // Check the size before reading, so a huge upload is never loaded into memory
        if (length == 0)
        {
            return (null, "Velg et bilde.");
        }

        if (length > MaxUploadBytes)
        {
            return (null, "Bildet kan være maks 10 MB.");
        }

        using var memory = new MemoryStream();

        await content.CopyToAsync(memory, cancellationToken);

        var data = memory.ToArray();

        if (DetectImageType(data) is null)
        {
            return (null, "Bare PNG, JPG eller WebP er tillatt.");
        }

        var resized = ResizeToWebp(data, maxSize);

        return resized is null ? (null, "Kunne ikke lese bildet.") : (resized, null);
    }

    // Real file type from the first bytes ("magic numbers"), not from the file name
    private static string? DetectImageType(byte[] data)
    {
        if (StartsWith(data, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return ".png";
        }

        if (StartsWith(data, [0xFF, 0xD8, 0xFF]))
        {
            return ".jpg";
        }

        if (StartsWith(data, "RIFF"u8.ToArray()) && data.Skip(8).Take(4).SequenceEqual("WEBP"u8.ToArray()))
        {
            return ".webp";
        }

        return null;
    }

    // Fits the image inside maxSize x maxSize(keeps proportions) and saves it as WebP.
    // A new file is created, so EXIF data like GPS location is not kept.
    private static byte[]? ResizeToWebp(byte[] data, int maxSize)
    {
        using var codec = SKCodec.Create(new MemoryStream(data));
        if (codec is null)
        {
            return null;
        }

        // A small file can unpack into a gigantic picture ("image bomb"); check the size before decoding
        if ((long)codec.Info.Width * codec.Info.Height > MaxPixels)
        {
            return null;
        }

        // A JPEG can be unpacked straight at 1/2, 1/4 or 1/8 size: a 48 MP photo never fills the memory
        // (PNG and WebP keep their full size here and are shrunk below)
        // The smallest step that is still at least maxSize, so the photo stays sharp
        var size = codec.Info.Size;
        foreach (var step in new[] { 0.125f, 0.25f, 0.5f })
        {
            var scaled = codec.GetScaledDimensions(step);
            if (Math.Max(scaled.Width, scaled.Height) >= maxSize)
            {
                size = scaled;
                break;
            }
        }

        using var decoded = SKBitmap.Decode(codec, codec.Info.WithSize(size.Width, size.Height)
            .WithColorType(SKImageInfo.PlatformColorType)
            .WithAlphaType(codec.Info.AlphaType == SKAlphaType.Opaque ? SKAlphaType.Opaque : SKAlphaType.Premul));
        if (decoded is null)
        {
            return null;
        }

        var scale = Math.Min(1.0, (double)maxSize / Math.Max(decoded.Width, decoded.Height));
        var width = Math.Max(1, (int)Math.Round(decoded.Width * scale));
        var height = Math.Max(1, (int)Math.Round(decoded.Height * scale));
        using var resized = decoded.Resize(new SKImageInfo(width, height),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        if (resized is null)
        {
            return null;
        }

        // Phone photos are often stored sideways with a "rotate me" flag; apply it.
        // Rotated after shrinking, so the extra copy is small (not a second full-size photo in memory)
        using var upright = ApplyOrientation(resized, codec.EncodedOrigin);
        using var image = SKImage.FromBitmap(upright);
        using var encoded = image.Encode(SKEncodedImageFormat.Webp, 80);
        return encoded?.ToArray();
    }

    // Returns an upright copy of the bitmap (handles 90, 180 and 270 degree photos)
    private static SKBitmap ApplyOrientation(SKBitmap bitmap, SKEncodedOrigin origin)
    {
        var degrees = origin switch
        {
            SKEncodedOrigin.BottomRight => 180,
            SKEncodedOrigin.RightTop => 90,
            SKEncodedOrigin.LeftBottom => 270,
            _ => 0
        };

        var swap = degrees is 90 or 270;
        var result = new SKBitmap(swap ? bitmap.Height : bitmap.Width, swap ? bitmap.Width : bitmap.Height);
        using var canvas = new SKCanvas(result);
        canvas.Translate(result.Width / 2f, result.Height / 2f);
        canvas.RotateDegrees(degrees);
        canvas.Translate(-bitmap.Width / 2f, -bitmap.Height / 2f);
        canvas.DrawBitmap(bitmap, 0, 0, new SKSamplingOptions(SKFilterMode.Linear));
        return result;
    }

    private static bool StartsWith(byte[] data, byte[] prefix) =>
        data.Length >= prefix.Length && data.Take(prefix.Length).SequenceEqual(prefix);
}