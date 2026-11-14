using Volo.Abp.Modularity;

namespace Acme.MyProject;

[DependsOn(
    typeof(MyProjectDomainModule),
    typeof(MyProjectTestBaseModule)
)]
public class MyProjectDomainTestModule : AbpModule
{

}
