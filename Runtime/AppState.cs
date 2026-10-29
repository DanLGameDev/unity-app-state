using System;

namespace DGP.AppState
{
    public abstract class AppState
    {
        public AppState Parent { get; set; }

        /// <summary>Acquire resources (scenes, assets). Called once on first entry.</summary>
        public virtual void Load() { }
        /// <summary>Release resources. Called once on removal from the stack.</summary>
        public virtual void Unload() { }
        /// <summary>Join the active chain. Called when pushed or when a child is popped.</summary>
        public virtual void Activate() { }
        /// <summary>Leave the active chain. Called when popped or when a child is pushed.</summary>
        public virtual void Deactivate() { }
        /// <summary>Become the topmost state. Owns input and commands.</summary>
        public virtual void Focus() { }
        /// <summary>Lose topmost status to another state.</summary>
        public virtual void Blur() { }
    }

    public abstract class AppState<TParent> : AppState where TParent : AppState
    {
        public static Type ParentType => typeof(TParent);
    }
}
