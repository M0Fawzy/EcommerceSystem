using Acme.MyProject.Samples;
using Xunit;

namespace Acme.MyProject.EntityFrameworkCore.Domains;

[Collection(MyProjectTestConsts.CollectionDefinitionName)]
public class EfCoreSampleDomainTests : SampleDomainTests<MyProjectEntityFrameworkCoreTestModule>
{

}
