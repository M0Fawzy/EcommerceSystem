using Xunit;

namespace Acme.MyProject.EntityFrameworkCore;

[CollectionDefinition(MyProjectTestConsts.CollectionDefinitionName)]
public class MyProjectEntityFrameworkCoreCollection : ICollectionFixture<MyProjectEntityFrameworkCoreFixture>
{

}
