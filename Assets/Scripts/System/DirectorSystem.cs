using System;
using QFramework;

namespace Holygrail
{
    public class DirectorSystem : AbstractSystem
    {
        private const int AreaCapacity = 2;
        private DirectorModel Model => this.GetModel<DirectorModel>();
        private long mLastRunId;

        protected override void OnInit()
        {
        }

        public bool IsAllowed(string actorId, DirectorBehavior behavior, DirectorTarget target)
        {
            if (string.IsNullOrWhiteSpace(actorId))
            {
                return false;
            }

            if (behavior == DirectorBehavior.Wait || behavior == DirectorBehavior.Retreat ||
                behavior == DirectorBehavior.Recover || behavior == DirectorBehavior.Stagger ||
                behavior == DirectorBehavior.Guard)
            {
                return target.Kind == DirectorTargetKind.None && string.IsNullOrEmpty(target.Id);
            }

            if (string.IsNullOrWhiteSpace(target.Id))
            {
                return false;
            }

            switch (behavior)
            {
                case DirectorBehavior.Explore:
                    return target.Kind == DirectorTargetKind.Area && HasAreaSpace(actorId, target.Id);
                case DirectorBehavior.Hunt:
                case DirectorBehavior.Strafe:
                case DirectorBehavior.Attack:
                case DirectorBehavior.SeekAlly:
                    return target.Kind == DirectorTargetKind.Actor && target.Id != actorId;
                case DirectorBehavior.UseDevice:
                    return target.Kind == DirectorTargetKind.Device && CanReserveDevice(actorId, target.Id);
                default:
                    return false;
            }
        }

        public float GetUtilityModifier(string actorId, DirectorBehavior behavior, DirectorTarget target)
        {
            return Model.UtilityModifiers.TryGetValue(behavior, out var modifier) ? modifier : 1f;
        }

        public void SetUtilityModifier(DirectorBehavior behavior, float modifier)
        {
            if (float.IsNaN(modifier) || float.IsInfinity(modifier) || modifier < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(modifier));
            }

            Model.UtilityModifiers[behavior] = modifier;
        }

        public bool TryStartBehavior(string actorId, DirectorBehavior behavior, DirectorTarget target, out DirectorRun run)
        {
            run = default;
            if (!IsAllowed(actorId, behavior, target) || Model.ActiveRuns.ContainsKey(actorId))
            {
                return false;
            }

            // 在主线程同一次调用内提交预约，避免两个角色同时拿到最后一个名额。
            run = new DirectorRun(++mLastRunId, behavior, target);
            Model.ActiveRuns.Add(actorId, run);
            if (target.Kind == DirectorTargetKind.Area &&
                (!Model.ActorAreas.TryGetValue(actorId, out var currentArea) || currentArea != target.Id))
            {
                Model.PendingArrivals.Add(actorId);
            }

            OnBehaviorChanged(actorId, run);
            return true;
        }

        public bool TryConfirmArrival(string actorId, long runId)
        {
            if (!Model.TryGetActiveRun(actorId, out var run) || run.Id != runId ||
                run.Target.Kind != DirectorTargetKind.Area)
            {
                return false;
            }

            if (Model.ActorAreas.TryGetValue(actorId, out var currentArea) && currentArea == run.Target.Id)
            {
                return true;
            }

            return Model.PendingArrivals.Contains(actorId) && TrySetActorArea(actorId, run.Target.Id);
        }

        public bool TryFinishBehavior(string actorId, long runId)
        {
            if (!Model.TryGetActiveRun(actorId, out var run) || run.Id != runId)
            {
                return false;
            }

            Model.PendingArrivals.Remove(actorId);
            return Model.ActiveRuns.Remove(actorId);
        }

        internal bool TryApplyInvitation(string actorId, long runId, string choiceId)
        {
            if (!Model.TryGetActiveRun(actorId, out var run) || run.Id != runId ||
                run.Behavior != DirectorBehavior.SeekAlly || run.Target.Id != "player" ||
                (choiceId != "accept" && choiceId != "decline"))
            {
                return false;
            }

            Model.LastInvitationChoice = choiceId;
            if (choiceId == "accept")
            {
                Model.PlayerAllies.Add(actorId);
            }
            return true;
        }

        public bool TrySetActorArea(string actorId, string areaId)
        {
            if (string.IsNullOrWhiteSpace(actorId))
            {
                return false;
            }

            if (areaId == null)
            {
                Model.ActorAreas.Remove(actorId);
                return true;
            }

            if (string.IsNullOrWhiteSpace(areaId) || !HasAreaSpace(actorId, areaId))
            {
                return false;
            }

            Model.ActorAreas[actorId] = areaId;
            if (Model.TryGetActiveRun(actorId, out var run) &&
                run.Target.Kind == DirectorTargetKind.Area && run.Target.Id == areaId)
            {
                Model.PendingArrivals.Remove(actorId);
            }

            return true;
        }

        public void SetDeviceAvailable(string deviceId, bool available)
        {
            if (string.IsNullOrWhiteSpace(deviceId))
            {
                throw new ArgumentException("装置 ID 不能为空。", nameof(deviceId));
            }

            if (available)
            {
                Model.AvailableDevices.Add(deviceId);
            }
            else
            {
                Model.AvailableDevices.Remove(deviceId);
            }
        }

        internal void Reset()
        {
            Model.ActiveRuns.Clear();
            Model.PendingArrivals.Clear();
            Model.ActorAreas.Clear();
            Model.AvailableDevices.Clear();
            Model.PlayerAllies.Clear();
            Model.LastInvitationChoice = "";
            Model.UtilityModifiers.Clear();
        }

        private void OnBehaviorChanged(string actorId, DirectorRun run)
        {
            this.SendEvent(new DirectorBehaviorChangedEvent(actorId, run));
        }

        private bool HasAreaSpace(string actorId, string areaId)
        {
            var usedSlots = 0;
            foreach (var occupant in Model.ActorAreas)
            {
                if (occupant.Key != actorId && occupant.Value == areaId)
                {
                    usedSlots++;
                }
            }

            foreach (var reservedActor in Model.PendingArrivals)
            {
                if (reservedActor != actorId && Model.ActiveRuns[reservedActor].Target.Id == areaId)
                {
                    usedSlots++;
                }
            }

            return usedSlots < AreaCapacity;
        }

        private bool CanReserveDevice(string actorId, string deviceId)
        {
            if (!Model.AvailableDevices.Contains(deviceId))
            {
                return false;
            }

            foreach (var reservation in Model.ActiveRuns)
            {
                var target = reservation.Value.Target;
                if (reservation.Key != actorId && target.Kind == DirectorTargetKind.Device && target.Id == deviceId)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
