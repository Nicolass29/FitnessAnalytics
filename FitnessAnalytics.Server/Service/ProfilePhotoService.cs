using FitnessAnalytics.Server.Data;
using FitnessAnalytics.Server.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using StbImageSharp;
using StbImageWriteSharp;

namespace FitnessAnalytics.Server.Services;

public sealed class ProfilePhotoService(ApiContext db, ICurrentUserService currentUser)
{
    public const int MaxUploadSize = 5 * 1024 * 1024;
    public const int MaxRequestSize = MaxUploadSize + 16 * 1024;
    private const int MaxDimension = 4096;

    public async Task<ProfilePhoto?> GetAsync(CancellationToken ct)
    {
        var userId = await currentUser.GetUserIdAsync(ct);
        return await db.ProfilePhotos.AsNoTracking().SingleOrDefaultAsync(photo => photo.UserId == userId, ct);
    }

    public async Task<string> SaveAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length is <= 0 or > MaxUploadSize)
            throw new InvalidDataException("Escolha uma imagem de até 5 MB.");

        await using var stream = file.OpenReadStream();
        var bytes = new byte[(int)file.Length];
        await stream.ReadExactlyAsync(bytes, ct);
        var (content, contentType) = NormalizeImage(bytes);
        var userId = await currentUser.GetUserIdAsync(ct);
        var version = Guid.NewGuid();
        var photo = await db.ProfilePhotos.SingleOrDefaultAsync(item => item.UserId == userId, ct);
        if (photo is null)
        {
            var newPhoto = new ProfilePhoto { UserId = userId, Version = version, Content = content, ContentType = contentType };
            db.ProfilePhotos.Add(newPhoto);
            try
            {
                await db.SaveChangesAsync(ct);
                return ProfilePhoto.Url(version);
            }
            catch (DbUpdateException error) when (error.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "pk_profile_photos" })
            {
                db.Entry(newPhoto).State = EntityState.Detached;
                photo = await db.ProfilePhotos.SingleAsync(item => item.UserId == userId, ct);
            }
        }

        photo.Content = content;
        photo.ContentType = contentType;
        photo.Version = version;
        await db.SaveChangesAsync(ct);
        return ProfilePhoto.Url(version);
    }

    private static (byte[] Content, string ContentType) NormalizeImage(byte[] bytes)
    {
        var png = bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var jpeg = bytes.AsSpan().StartsWith(new byte[] { 255, 216, 255 });
        if (!png && !jpeg) throw new InvalidDataException("Escolha uma foto JPG ou PNG.");

        ImageResult image;
        try
        {
            using var input = new MemoryStream(bytes, writable: false);
            var info = ImageInfo.FromStream(input);
            if (info is null || info.Value.Width is <= 0 or > MaxDimension || info.Value.Height is <= 0 or > MaxDimension)
                throw new InvalidDataException("Escolha uma imagem válida de até 4096 × 4096 pixels.");

            image = ImageResult.FromMemory(bytes, png
                ? StbImageSharp.ColorComponents.RedGreenBlueAlpha : StbImageSharp.ColorComponents.RedGreenBlue);
        }
        catch (InvalidOperationException error)
        {
            throw new InvalidDataException("Não foi possível ler a foto. Escolha outro arquivo.", error);
        }

        // Regrava apenas os pixels, sem metadados do arquivo original.
        using var output = new MemoryStream();
        var writer = new ImageWriter();
        if (png)
            writer.WritePng(image.Data, image.Width, image.Height, StbImageWriteSharp.ColorComponents.RedGreenBlueAlpha, output);
        else
            writer.WriteJpg(image.Data, image.Width, image.Height, StbImageWriteSharp.ColorComponents.RedGreenBlue, output, 90);

        if (output.Length > MaxUploadSize)
            throw new InvalidDataException("A foto processada ficou acima de 5 MB. Escolha uma imagem menor.");
        return (output.ToArray(), png ? "image/png" : "image/jpeg");
    }
}
