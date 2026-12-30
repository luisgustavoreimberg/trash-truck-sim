namespace TrashTruck.Core;

/// <summary>Why a stop was not collected.</summary>
public enum CollectionRefusal
{
    ShiftEnded,
    AlreadyCollected,
    DoesNotFit,
}
