using Acme.MyProject.Samples;
using Xunit;

namespace Acme.MyProject.EntityFrameworkCore.Applications;

[Collection(MyProjectTestConsts.CollectionDefinitionName)]
public class EfCoreSampleAppServiceTests : SampleAppServiceTests<MyProjectEntityFrameworkCoreTestModule>
{

}
