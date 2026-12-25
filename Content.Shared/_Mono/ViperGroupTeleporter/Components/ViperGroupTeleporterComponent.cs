using Content.Shared.Actions;
using Content.Shared._Mono.ViperGroupTeleporter.Systems;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Mono.ViperGroupTeleporter.Components;

/// <summary>
/// Viper Group version of the ninja DashAbility
/// Adds an action to teleport to clicked position
/// </summary>
[RegisterComponent, NetworkedComponent, Access(typeof(ViperGroupTeleporterSystem)), AutoGenerateComponentState]
public sealed partial class ViperGroupTeleporterComponent : Component
{
    /// <summary>
    /// The action id for teleporting
    /// </summary>
    [DataField]
    public EntProtoId<WorldTargetActionComponent> TeleportAction = "ActionViperGroupTeleporter";

    /// <summary>
    /// Do we want to check for the player holding the item? (I sure hope so)
    /// </summary>
    [DataField]
    public bool RequireItem = true;

    /// <summary>
    /// Is it a separate item from the player or is it itself the player?
    /// </summary>
    [DataField]
    public bool IsUser = false;

    [DataField, AutoNetworkedField]
    public EntityUid? TeleportActionEntity;
}

public sealed partial class ViperGroupTeleporterEvent : WorldTargetActionEvent;
