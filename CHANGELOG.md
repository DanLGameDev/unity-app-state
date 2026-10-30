## [Unreleased]
### Breaking
- `Push<T>()` uses the registered instance instead of creating a new one, so overlays must be registered first

### Changes
- Pushed overlays receive `Load` and `Unload` like other states
- States can be registered in any order; parents and children are linked whichever comes first
- Re-registering a state that is in the active chain or overlay stack throws
- Transitioning to a state whose parent isn't registered throws instead of skipping the parent
- `TransitionTo`, `Push` and `Pop` called from a lifecycle hook are queued until the current transition finishes
- `AppState.Parent` can no longer be set from outside the package
- Removed the unused `AppState<TParent>.ParentType`
- The debugger window only compiles when the `servicelocator` package is installed

## [1.0.0] - 2026-10-29
### Changes
- Initial release, extracted from Escape Engine
- `AppStateMachine` takes an optional `Action<string>` logger instead of a project logger
- Debugger window moved into the package at Tools > App State Machine
