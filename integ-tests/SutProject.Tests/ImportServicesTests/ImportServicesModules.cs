using DependencyModules.Runtime.Attributes;
using SecondarySutProject.ImportedServices;

namespace SutProject.Tests.ImportServicesTests;

[DependencyModule]
[ImportServices(typeof(GreetingServices))]
public partial class GreetingImportModule;

[DependencyModule]
[ImportServices(typeof(GreetingServices))]
public partial class SecondGreetingImportModule;
