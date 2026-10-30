# AppState

A small application state machine for Unity. Plain C#, no engine dependency in the runtime assembly.

- **Hierarchical states.** Derive from `AppState<TParent>` to nest a state under another. Entering a child loads and activates its parents first; moving between siblings leaves the shared parent alone.
- **Overlay stack.** `Push<T>()` and `Pop()` layer registered states (pause menus, dialogs) on top of the current state. Overlays are loaded and activated on their own, without their parent chain. Only the topmost state is focused.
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

States can be registered in any order, but a state's parent chain must be registered before you transition to it. Pushed overlays must be registered too.

Calling `TransitionTo`, `Push` or `Pop` from inside a lifecycle hook queues the request until the current transition finishes, so `CurrentState` still reports the old state right after the call.

## Editor

**Tools > App State Machine** shows the registered hierarchy, the active chain, the focused state and the overlay stack while in Play mode. It finds the machine through `DGP.ServiceLocator`, so it only compiles when the `servicelocator` package is installed. Register the machine there:

```csharp
ServiceLocator.RegisterService(machine);
```

## Installation

Add to `Packages/manifest.json`, pinning a release tag:

```json
"com.dgp.appstate": "git+https://github.com/DanLGameDev/unity-app-state.git#1.0.0"
```

To develop it in place, clone the repository into a project's `Packages` folder. An embedded copy overrides the manifest entry.
