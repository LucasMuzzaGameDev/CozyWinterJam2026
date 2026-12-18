using UnityEngine;

/// <summary>
/// One way of placing an object (single surface click, two-point hanging cord, ...).
/// The PlacementController only talks to this class, so new placement types never touch it.
/// </summary>
public abstract class PlacementMode
{
    protected readonly PlaceableObjectSO data;
    protected readonly PlacementContext context;

    protected PlacementMode(PlaceableObjectSO data, PlacementContext context)
    {
        this.data = data;
        this.context = context;
    }

    /// Create ghosts / markers. Return false if the setup is invalid (the mode is then discarded).
    public abstract bool Begin();

    /// Called every frame with the cursor position, updates the preview and the validity.
    public abstract void Tick(Vector2 screenPosition);

    public abstract void Rotate();

    /// Called on click. Returns true when the object is completely placed,
    /// false when it was rejected or when more input is needed (e.g. the second anchor).
    public abstract bool Confirm();

    /// Called on the cancel/return input. Return true if the mode stepped back and stays active,
    /// false to let the controller drop the selection.
    public virtual bool StepBack() => false;

    /// Destroy every ghost and marker this mode created.
    public abstract void End();
}