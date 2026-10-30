namespace DGP.AppState
{
    public abstract class AppState
    {
        public AppState Parent { get; internal set; }

        /// <summary>Acquire resources (scenes, assets). Called before Activate when the state enters the active chain or is pushed.</summary>
        public virtual void Load() { }
        /// <summary>Release resources. Called after Deactivate when the state leaves the active chain or is popped.</summary>
        public virtual void Unload() { }
        /// <summary>Join the active chain or overlay stack. Parents activate before their children.</summary>
        public virtual void Activate() { }
        /// <summary>Leave the active chain or overlay stack. Children deactivate before their parents.</summary>
        public virtual void Deactivate() { }
        /// <summary>Become the topmost state. Owns input and commands.</summary>
        public virtual void Focus() { }
        /// <summary>Lose topmost status, either by leaving or by having an overlay pushed above it.</summary>
        public virtual void Blur() { }
    }

    public abstract class AppState<TParent> : AppState where TParent : AppState { }
}
