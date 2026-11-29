using Content.Shared.Examine;
using Robust.Shared.Map;

namespace Content.Shared._Rat.Overwatch;

/// <summary>
/// Mono: Allows players viewing through a camera via an Overwatch console to examine what the camera can see,
/// without being able to interact with or grab anything.
/// </summary>
public sealed class OverwatchExamineSystem : EntitySystem
{
    [Dependency] private readonly ExamineSystemShared _examine = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();

        // Mono: subscribe to the examine-only range override raised while viewing through an Overwatch camera.
        SubscribeLocalEvent<RatOverwatchWatchingComponent, ExamineRangeOverrideEvent>(OnExamineRangeOverride);
    }

    private void OnExamineRangeOverride(Entity<RatOverwatchWatchingComponent> ent, ref ExamineRangeOverrideEvent args)
    {
        if (!ent.Comp.Watching.HasValue)
            return;

        var watchedXform = Transform(ent.Comp.Watching.Value);
        var targetXform = Transform(args.Examined);

        // Mono: Must be near the watched camera, not near the watcher's body.
        if (watchedXform.MapID != targetXform.MapID)
            return;

        var watchedPos = _transform.GetMapCoordinates(watchedXform);
        var targetPos = _transform.GetMapCoordinates(targetXform);

        // Mono: only allow examining what the camera wearer could see themselves.
        if (!_examine.InRangeUnOccluded(watchedPos, targetPos, ExamineSystemShared.ExamineRange, null))
            return;

        args.Handled = true;
        args.InRange = true;
    }
}
