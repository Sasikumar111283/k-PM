# Modular Monolith Architecture

## Module Boundary Rules

This solution follows a modular monolith architecture to maintain clean boundaries between logical domains while keeping a single deployable unit.

### Core Principle
Each module is a bounded context with an internal implementation and a public interface contract.

### Cross-Module Communication

**✅ ALLOWED:**
- Depend on `IXxxModule` interface contracts from other modules
- Call operations exposed through module interfaces
- Share DTOs/contracts defined in module interfaces

**❌ NOT ALLOWED:**
- Direct references to module implementation classes (`XxxModule.cs`, internal services, etc.)
- Direct database table access across module boundaries
- Implementation details leaking outside module folders

### Module Structure

Each module (`Scheduling`, `ClinicalIntelligence`, `UserManagement`, `Notifications`) contains:
- `IXxxModule.cs` — Internal interface contract (public dependencies)
- `XxxModule.cs` — Module registration and DI setup
- Implementation folders (created in feature stories)

### Example: Adding Cross-Module Dependency

If UserManagement needs to call Scheduling functionality:

```csharp
// UserManagement/SomeService.cs
public class SomeService
{
    private readonly ISchedulingModule _scheduling;
    
    public SomeService(ISchedulingModule scheduling)
    {
        _scheduling = scheduling; // ✅ This is the contract, it's OK
    }
}

// NOT this (❌ Wrong):
// public SomeService(SchedulingModule scheduling) { } // ❌ Direct class dependency
```

### Module Registration

In `Program.cs`, modules are registered in dependency order:

```csharp
builder.Services
    .AddSchedulingModule()
    .AddClinicalIntelligenceModule()
    .AddUserManagementModule()
    .AddNotificationsModule();
```

Each `AddXxxModule()` extension registers both the interface and any implementation classes needed by that module only.

## Future Enhancement: Vertical Slice Architecture

When the application scales beyond a single deployment unit, this modular structure can be refactored into separate microservices with minimal changes to the boundary interfaces.
