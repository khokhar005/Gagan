using PIEP.Models.Enums;
using PIEP.Models.ViewModels;

namespace PIEP.BLL.Interfaces;

public interface IDemoContextService
{
    DemoUserContext GetUserContext(DemoRole role);
    DemoUserContext GetUserContext(string? roleKey);
    IReadOnlyList<DemoUserContext> GetAllDemoRoles();
}
