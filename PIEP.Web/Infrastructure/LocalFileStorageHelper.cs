using System.Security.Cryptography;
using PIEP.DAL.Storage;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;

namespace PIEP.Web.Infrastructure;

public interface ILocalFileStorageHelper
{
    Task<UploadedFilePayload> SaveProposalFileAsync(
        int proposalId,
        IFormFile file,
        DocCategory category,
        string? periodOrRef = null,
        string? remarks = null,
        CancellationToken cancellationToken = default);

    string? ResolvePhysicalPath(string storageRelPath);
}

public class LocalFileStorageHelper : ILocalFileStorageHelper
{
    public const long MaxFileSizeBytes = 209_715_200; // 200 MB

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
        ".csv", ".txt", ".png", ".jpg", ".jpeg", ".zip"
    };

    private readonly string _appDataRoot;

    public LocalFileStorageHelper(JsonStorageOptions storageOptions)
    {
        _appDataRoot = Path.GetFullPath(storageOptions.AppDataPath);
    }

    public async Task<UploadedFilePayload> SaveProposalFileAsync(
        int proposalId,
        IFormFile file,
        DocCategory category,
        string? periodOrRef = null,
        string? remarks = null,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
            throw new InvalidOperationException("Uploaded file is empty.");

        if (file.Length > MaxFileSizeBytes)
            throw new InvalidOperationException($"File '{file.FileName}' exceeds the maximum 200 MB limit.");

        var originalName = Path.GetFileName(file.FileName);
        var ext = Path.GetExtension(originalName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
        {
            throw new InvalidOperationException(
                $"File type '{ext}' is not permitted. Allowed types: {string.Join(", ", AllowedExtensions)}.");
        }

        var safeBaseName = string.Concat(
            Path.GetFileNameWithoutExtension(originalName)
                .Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' ? ch : '_'));
        if (safeBaseName.Length > 80) safeBaseName = safeBaseName[..80];

        var storedFileName = $"{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid().ToString("N")[..8]}_{safeBaseName}{ext}";

        var targetDir = Path.Combine(_appDataRoot, "Uploads", proposalId.ToString());
        Directory.CreateDirectory(targetDir);

        var fullPath = Path.Combine(targetDir, storedFileName);
        string checksum;

        using (var sha = SHA256.Create())
        await using (var outStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        await using (var inStream = file.OpenReadStream())
        {
            var buffer = new byte[81920];
            int bytesRead;
            while ((bytesRead = await inStream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
            {
                await outStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken).ConfigureAwait(false);
                sha.TransformBlock(buffer, 0, bytesRead, null, 0);
            }
            sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
            checksum = Convert.ToHexString(sha.Hash!).ToLowerInvariant();
        }

        var relPath = $"Uploads/{proposalId}/{storedFileName}";
        return new UploadedFilePayload
        {
            OriginalFileName = originalName,
            StorageRelPath = relPath,
            FileSizeBytes = file.Length,
            Sha256Checksum = checksum,
            DocCategory = category,
            PeriodOrRef = periodOrRef,
            Remarks = remarks
        };
    }

    public string? ResolvePhysicalPath(string storageRelPath)
    {
        if (string.IsNullOrWhiteSpace(storageRelPath)) return null;

        var normalized = storageRelPath.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
        var candidate = Path.GetFullPath(Path.Combine(_appDataRoot, normalized));

        // Guard against path traversal outside /App_Data/
        if (!candidate.StartsWith(_appDataRoot, StringComparison.OrdinalIgnoreCase))
            return null;

        return File.Exists(candidate) ? candidate : null;
    }
}
