; Shipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 1.0.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DM0001 | DependencyModules | Error | The generator failed; registrations may be missing.
DM0002 | DependencyModules | Warning | A service type cannot be constructed and was not registered.
DM0003 | DependencyModules | Error | A module marked with [DependencyModule] is not partial.
DM0004 | DependencyModules | Error | Two conventions in one module register a type as the same service type.
DM0005 | DependencyModules | Warning | A convention matched no types.
DM0006 | DependencyModules | Warning | A convention matched a type with no accessible constructor.
DM0007 | DependencyModules | Error | Two decorators of one service share an order.
DM0008 | DependencyModules | Warning | A service marked for interception cannot be wrapped.
DM0009 | DependencyModules | Error | A convention declaration could not be read.
DM0010 | DependencyModules | Info | A service is registered by convention.
DM0011 | DependencyModules | Info | A service is registered only when an environment condition holds.
DM0012 | DependencyModules | Warning | An environment condition names nothing to test.
DM0013 | DependencyModules | Warning | A service registered as an open generic cannot be decorated.
DM0014 | DependencyModules | Warning | A generic type cannot be cross-wired.
DM0015 | DependencyModules | Warning | An interceptor does not apply to every member it was applied to.
DM0016 | DependencyModules | Warning | An assembly-level module attribute's namespace is not imported.

## Release 1.1.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DM0017 | DependencyModules | Error | A dependency module is declared inside another type.
DM0018 | DependencyModules | Warning | A module with settable properties relies on generated equality.
DM0019 | DependencyModules | Error | An assembly-level module attribute is outside the entry point file.

## Release 1.2.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DM0020 | DependencyModules | Warning | An interception is applied by no module, so it never runs.
DM0021 | DependencyModules | Warning | [Mock] and [TestExport] name one service on the same test method.
DM0022 | DependencyModules | Warning | A decorator names an implementation while factories are generated.

## Release 1.6.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DM0023 | DependencyModules | Warning | A factory method with a service attribute cannot be called by the generated module.
DM0024 | DependencyModules | Warning | A cross-wired class declares no interface but inherits one.
DM0025 | DependencyModules | Warning | A [Decorator] class is not applied.

### Removed Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DM0022 | DependencyModules | Warning | A decorator names an implementation while factories are generated.

## Release 1.8.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DM0026 | DependencyModules | Disabled | A service attribute does not name its service type.
DM0027 | DependencyModules | Warning | A collection item cannot be built.
DM0028 | DependencyModules | Error | Two map items have the same key.
DM0029 | DependencyModules | Error | List items use more than one order scheme.
DM0030 | DependencyModules | Warning | A Func parameter gets no registration.
DM0031 | DependencyModules | Warning | A [FromConstructor] parameter cannot be built.

## Release 1.9.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DM0032 | DependencyModules | Error | [ImportServices] cannot select a method.
DM0033 | DependencyModules | Error | [ImportServices] names a method that cannot be imported.
DM0034 | DependencyModules | Error | An imported method takes ServiceCollection.
DM0035 | DependencyModules | Error | A required parameter of an imported method cannot be supplied.
DM0036 | DependencyModules | Error | An imported parameter conflicts with another member.
