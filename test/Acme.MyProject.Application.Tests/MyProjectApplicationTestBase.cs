using Volo.Abp.Modularity;

namespace Acme.MyProject;

public abstract class MyProjectApplicationTestBase<TStartupModule> : MyProjectTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
