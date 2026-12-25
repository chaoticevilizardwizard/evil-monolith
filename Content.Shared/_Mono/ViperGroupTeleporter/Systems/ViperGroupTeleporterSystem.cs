using Content.Shared.Actions;
using Content.Shared.Charges.Components;
using Content.Shared.Charges.Systems;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Events;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared._Mono.ViperGroupTeleporter.Components;
using Content.Shared.Popups;
using Content.Shared.Examine;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

namespace Content.Shared._Mono.ViperGroupTeleporter.Systems;

/// <summary>
/// Viper Group version of the ninja dash
/// Handles teleport logic including charge consumption and checking attempts
/// </summary>
public sealed partial class ViperGroupTeleporterSystem : EntitySystem
{
    [Dependency] private ActionContainerSystem _actionContainer = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedChargesSystem _charges = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private PullingSystem _pullingSystem = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedActionsSystem _actions = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ViperGroupTeleporterComponent, GetItemActionsEvent>(OnGetActions);
        SubscribeLocalEvent<ViperGroupTeleporterComponent, ViperGroupTeleporterEvent>(OnTeleport);
        SubscribeLocalEvent<ViperGroupTeleporterComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<ViperGroupTeleporterComponent, ComponentInit>(OnComponentInit);
        SubscribeLocalEvent<ViperGroupTeleporterComponent, ComponentShutdown>(OnComponentShutdown);
    }

    private void OnMapInit(Entity<ViperGroupTeleporterComponent> ent, ref MapInitEvent args)
    {
        var (uid, comp) = ent;
        _actionContainer.EnsureAction(uid, ref comp.TeleportActionEntity, comp.TeleportAction);
        Dirty(uid, comp);
    }

    private void OnComponentInit(EntityUid uid, ViperGroupTeleporterComponent comp, ref ComponentInit args)
    {
        if (comp.IsUser)
            comp.TeleportActionEntity = _actions.AddAction(uid, comp.TeleportAction);
    }

    private void OnComponentShutdown(EntityUid uid, ViperGroupTeleporterComponent comp, ref ComponentShutdown args)
    {
        if (comp.IsUser)
            _actions.RemoveAction(comp.TeleportActionEntity);
    }

    private void OnGetActions(Entity<ViperGroupTeleporterComponent> ent, ref GetItemActionsEvent args)
    {
        if (CheckTeleport(ent, args.User))
            args.AddAction(ent.Comp.TeleportActionEntity);
    }

    /// <summary>
    /// Handle charges and teleport to a visible location
    /// </summary>
    private void OnTeleport(Entity<ViperGroupTeleporterComponent> ent, ref ViperGroupTeleporterEvent args)
    {
        if (!_timing.IsFirstTimePredicted)
            return;

        var (uid, comp) = ent;
        var user = args.Performer;
        if (!CheckTeleport(uid, user))
            return;

        if (ent.Comp.RequireItem && !_hands.IsHolding(user, uid, out var _) && ent.Owner != args.Performer)
        {
            _popup.PopupClient(Loc.GetString("viper-group-teleporter-not-held", ("item", uid)), user, user);
            return;
        }

        var origin = _transform.GetMapCoordinates(user);
        var target = _transform.ToMapCoordinates(args.Target);
        if (!_examine.InRangeUnOccluded(origin, target, SharedInteractionSystem.MaxRaycastRange, null))
        {
            // can only teleport if the destination is visible on screen, no cheaters cannot teleport behind walls if they have fov cheats, i tested it
            _popup.PopupClient(Loc.GetString("viper-group-teleporter-cant-see", ("item", uid)), user, user);
            return;
        }

        if (!_charges.TryUseCharge(uid))
        {
            _popup.PopupClient(Loc.GetString("viper-group-teleporter-no-charges", ("item", uid)), user, user);
            return;
        }

        // Check if the user is BEING pulled, and escape if so
        if (TryComp<PullableComponent>(user, out var pull) && _pullingSystem.IsPulled(user, pull))
            _pullingSystem.TryStopPull(user, pull);

        // Check if the user is pulling anything, and drop it if so
        if (TryComp<PullerComponent>(user, out var puller) && TryComp<PullableComponent>(puller.Pulling, out var pullable))
            _pullingSystem.TryStopPull(puller.Pulling.Value, pullable);

        var xform = Transform(user);
        _transform.SetCoordinates(user, xform, args.Target);
        _transform.AttachToGridOrMap(user, xform);
        args.Handled = true;
    }

    public bool CheckTeleport(EntityUid uid, EntityUid user)
    {
        var ev = new CheckViperGroupTeleporterEvent(user);
        RaiseLocalEvent(uid, ref ev);
        return !ev.Cancelled;
    }
}

/// <summary>
/// raised before adding the teleport action and when using the action.
/// </summary>
[ByRefEvent]
public record struct CheckViperGroupTeleporterEvent(EntityUid User, bool Cancelled = false);
