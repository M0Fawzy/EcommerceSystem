using Microsoft.AspNetCore.Builder;
using Acme.MyProject;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();

builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("Acme.MyProject.Web.csproj");
await builder.RunAbpModuleAsync<MyProjectWebTestModule>(applicationName: "Acme.MyProject.Web" );

public partial class Program
{
}
