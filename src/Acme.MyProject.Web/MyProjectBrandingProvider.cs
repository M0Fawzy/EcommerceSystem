using Microsoft.Extensions.Localization;
using Acme.MyProject.Localization;
using Volo.Abp.Ui.Branding;
using Volo.Abp.DependencyInjection;

namespace Acme.MyProject.Web;

[Dependency(ReplaceServices = true)]
public class MyProjectBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<MyProjectResource> _localizer;

    public MyProjectBrandingProvider(IStringLocalizer<MyProjectResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["AppName"];
}
