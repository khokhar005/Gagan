using PIEP.Models.Entities;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Interfaces;

public interface IQueryWorkflowService
{
    Task<InfoRequestThread> RaiseQueryAsync(
        RaiseQueryRequest request,
        List<UploadedFilePayload>? queryFiles,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    Task<(InfoRequestThread Thread, SubmissionBatch Batch)> SaveMakerDraftBatchAsync(
        MakerDraftBatchRequest request,
        List<UploadedFilePayload> attachments,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    Task<(InfoRequestThread Thread, SubmissionBatch Batch)> CheckerSignAndSubmitBatchAsync(
        CheckerSignBatchRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);

    Task<(InfoRequestThread Thread, SubmissionBatch Batch)> OfficerReviewBatchAsync(
        OfficerReviewBatchRequest request,
        DemoUserContext actor,
        string ipAddress,
        CancellationToken cancellationToken = default);
}
