# AppState

A small application state machine for Unity. Plain C#, no engine dependency in the runtime assembly.

- **Hierarchical states.** Derive from `AppState<TParent>` to nest a state under another. Entering a child loads and activates its parents first; moving between siblings leaves the shared parent alone.
- **Overlay stack.** `Push<T>()` and `Pop()` layer states (pause menus, dialogs) on top of the current state. Only the topmost state is focused.
- **Lifecycle hooks.** `Load`, `Unload`, `Activate`, `Deactivate`, `Focus`, `Blur`.

## Usage

```csharp
public class GameplayState : AppState
{
    public override void Activate() { /* ... */ }
}

public class PausedState : AppState { }

var machine = new AppStateMachine(Debug.Log);
machine.RegisterState(new GameplayState());
machine.RegisterState(new PausedState());

machine.TransitionTo<GameplayState>();
machine.Push<PausedState>();
machine.Pop();
```

Register a parent before its children so the `Parent` link can be resolved.

## Editor

**Tools > App State Machine** shows the registered hierarchy, the active chain, the focused state and the overlay stack while in Play mode. It finds the machine through `DGP.ServiceLocator`, so register it there:

```csharp
ServiceLocator.RegisterService(machine);
```

## Installation

Add to `Packages/manifest.json`, pinning a release tag:

```json
"com.dgp.appstate": "git+https://github.com/DanLGameDev/unity-app-state.git#1.0.0"
```

To develop it in place, clone the repository into a project's `Packages` folder. An embedded copy overrides the manifest entry.
