using PIEP.Models.Entities;
using PIEP.Models.Enums;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Interfaces;

public interface IDocumentVaultService
{
    Task<ProjectDocument> UploadVaultDocumentAsync(
        UploadVaultDocumentRequest request,
        UploadedFilePayload filePayload,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    Task<AmendmentRecord> AddAmendmentRecordAsync(
        AddAmendmentRequest request,
        UploadedFilePayload? letterFile,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    bool CanRoleUploadCategory(DemoRole role, DocCategory category, out string ruleReason);
}
