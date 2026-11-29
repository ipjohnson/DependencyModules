using DependencyModules.Runtime.Attributes;
using SecondarySutProject.ImportedServices;

namespace SutProject.VerificationGlueTests.ImportServicesTests;

[DependencyModule]
[ImportServices(typeof(GreetingServices))]
public partial class GreetingImportModule;

[DependencyModule]
[ImportServices(typeof(GreetingServices))]
public partial class SecondGreetingImportModule;
