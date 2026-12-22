using Vintagestory.API.Config;

namespace PottersCraft;

// Saved separately from throwing so old pulled profiles keep their dimensions.
internal enum FinishStage { Wet = 0, Resting = 1, Inverted = 2, Skimmed = 3, FinalDry = 4 }

public partial class WheelEntity
{
    internal FinishStage Finish { get; private set; }
    internal bool Inverted => Finish is FinishStage.Inverted or FinishStage.Skimmed;
    // World hours advance even while a chunk is unloaded. Only the server
    // authorizes transitions. The client uses its calendar for the countdown.
    double readyHour;
    double HoursLeft => Math.Max(0, readyHour - Api.World.Calendar.TotalHours);
    internal bool DryEnough => Finish == FinishStage.FinalDry && HoursLeft <= 0;
    internal string FinishHint => Finish switch
    {
        FinishStage.Resting when HoursLeft > 0 => Lang.Get("potterscraft:firming", Math.Ceiling(HoursLeft * 60)),
        FinishStage.Resting => Lang.Get("potterscraft:turn"),
        FinishStage.Inverted => Lang.Get("potterscraft:skim"),
        FinishStage.Skimmed => Lang.Get("potterscraft:hollow"),
        FinishStage.FinalDry when DryEnough => Lang.Get("potterscraft:dry"),
        _ => Lang.Get("potterscraft:drying", Math.Ceiling(HoursLeft * 60))
    };

    string SetFinish(FinishStage stage, double hours = 0)
    {
        Finish = stage;
        readyHour = Api.World.Calendar.TotalHours + hours;
        if (stage != FinishStage.Skimmed) stop = 0;
        MarkDirty();
        return null;
    }

    string FinishPiece(WheelAction action, long now, WheelUser actor = default)
    {
        // Only privileged Creative commands and panel packets can request Advance.
        // Skip one wait on this wheel without changing the shared world clock.
        if (action == WheelAction.Advance && HoursLeft > 0 && !Inverted)
            return SetFinish(Finish);
        if (Finish == FinishStage.Resting)
        {
            if (HoursLeft > 0) return "Still wet. Wait for leather-hard clay.";
            return action == WheelAction.Turn ? SetFinish(FinishStage.Inverted) : "Turn the vessel over first.";
        }
        if (Finish == FinishStage.FinalDry)
            return DryEnough ? "Lift the dry vessel." : "Wait until bone dry.";
        if (action == WheelAction.Kick)
        {
            stop = now + actor.SpinTime;
            MarkDirty();
            return null;
        }
        if (now >= stop) return "Kick the wheel first.";
        // The outer cut exposes the foot. A second center cut leaves a ring.
        if (Finish == FinishStage.Inverted)
            return action == WheelAction.Skim ? SetFinish(FinishStage.Skimmed) : "Skim the outside first.";
        return action == WheelAction.Hollow ? SetFinish(FinishStage.FinalDry, 8) : "Hollow the foot.";
    }
}
