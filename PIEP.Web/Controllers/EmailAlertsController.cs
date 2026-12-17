using Microsoft.AspNetCore.Mvc;
using PIEP.BLL.Interfaces;

namespace PIEP.Web.Controllers;

[Route("api/email-alerts")]
public class EmailAlertsController : Controller
{
    private readonly IAuditAndEmailService _auditAndEmailService;

    public EmailAlertsController(IAuditAndEmailService auditAndEmailService)
    {
        _auditAndEmailService = auditAndEmailService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? proposalId, CancellationToken cancellationToken)
    {
        var emails = await _auditAndEmailService.GetSimulatedEmailsAsync(proposalId, cancellationToken);
        var payload = emails.Select(e => new
        {
            e.EmailId,
            e.ProposalId,
            e.ProposalRef,
            e.ToEmails,
            e.CcEmails,
            e.Subject,
            e.BodyHtml,
            e.TriggeredByAction,
            Status = e.Status.ToString(),
            Timestamp = (e.SentOn ?? e.CreatedOn).ToLocalTime().ToString("dd MMM yyyy, hh:mm tt")
        });

        return Json(new
        {
            count = emails.Count,
            items = payload
        });
    }
}
