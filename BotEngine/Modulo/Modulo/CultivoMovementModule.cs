using System;
using System.Collections.Generic;
using System.Linq;

namespace Full_Bot
{
    internal static class CultivoMovementModule
    {
        private static float _lastCheckX;
        private static float _lastCheckZ;
        private static DateTime _lastCheckUtc = DateTime.MinValue;
        private static DateTime _lastAutoPathSentUtc = DateTime.MinValue;
        private static bool _autoPathStartedForTarget;

        internal static double Dist2D(float x1, float z1, float x2, float z2)
        {
            double dx = x1 - x2;
            double dz = z1 - z2;
            return Math.Sqrt((dx * dx) + (dz * dz));
        }

        internal static bool HasEquippedFlyer(PlayerCore player)
        {
            var equipped = player?.GetEquippedItemsDetailed();
            return equipped != null && equipped.Any(eq => eq != null && eq.SlotType == EquippedSlotType.Flyer && eq.ItemId > 0u);
        }

        private static bool NeedsMoveAutoPath(PlayerCore player, bool destChanged, DateTime now)
        {
            if (destChanged || !_autoPathStartedForTarget)
            {
                if ((now - _lastAutoPathSentUtc).TotalMilliseconds < 1500)
                    return false;

                _lastCheckX = player.X;
                _lastCheckZ = player.Z;
                _lastCheckUtc = now;
                _lastAutoPathSentUtc = now;
                _autoPathStartedForTarget = true;
                return true;
            }

            if ((now - _lastCheckUtc).TotalMilliseconds < 2000)
                return false;

            double moved = Dist2D(_lastCheckX, _lastCheckZ, player.X, player.Z);
            _lastCheckX = player.X;
            _lastCheckZ = player.Z;
            _lastCheckUtc = now;

            if (player.Idle == 1u && moved < 0.5 && (now - _lastAutoPathSentUtc).TotalMilliseconds >= 2000)
            {
                _lastAutoPathSentUtc = now;
                return true;
            }

            return false;
        }

        internal static bool NavigateWithFlightSupport(
            PlayerCore player,
            CharBotConfig cfg,
            QuestCycleSession session,
            NavMovementState navState,
            NavigationTarget target,
            string logTag,
            double arrivalRadius = 5.5,
            bool passQuestAndNpcIds = false)
        {
            if (player == null || cfg == null || session == null || target == null)
                return false;

            DateTime now = DateTime.UtcNow;
            double dist2D = Dist2D(player.X, player.Z, target.X, target.Z);
            bool isFlying = player.MoveMode == CultivoQuestCycleHelpers.MoveModeFlying;
            double effectiveRadius = Math.Max(arrivalRadius, 5.0);

            bool destChanged = !session.HasLastNavTarget ||
                               Dist2D(session.LastNavTargetX, session.LastNavTargetZ, target.X, target.Z) > 1.5;

            if (destChanged)
            {
                session.LastNavTargetX = target.X;
                session.LastNavTargetZ = target.Z;
                session.HasLastNavTarget = true;
                session.AppliedAltitudeForCurrentFlight = false;
                _autoPathStartedForTarget = false;
            }

            if (dist2D <= effectiveRadius)
            {
                if (isFlying)
                {
                    if (now >= session.NextFlyControlUtc)
                    {
                        player.ToggleFlyState();
                        session.AppliedAltitudeForCurrentFlight = false;
                        session.NextFlyControlUtc = now.AddMilliseconds(2500);
                    }
                    return false;
                }

                if (player.Idle == 0u)
                    return false;

                session.AppliedAltitudeForCurrentFlight = false;
                session.HasLastNavTarget = false;
                _autoPathStartedForTarget = false;
                return true;
            }

            if (NeedsMoveAutoPath(player, destChanged, now))
                player.MoveAutoPath(target.X, target.Y, target.Z);

            bool shouldFly = dist2D > 200.0;
            isFlying = player.MoveMode == CultivoQuestCycleHelpers.MoveModeFlying;

            if (shouldFly)
            {
                if (!isFlying)
                {
                    if (now >= session.NextFlyControlUtc)
                    {
                        player.ToggleFlyState();
                        session.AppliedAltitudeForCurrentFlight = false;
                        session.NextFlyControlUtc = now.AddMilliseconds(2500);
                        isFlying = player.MoveMode == CultivoQuestCycleHelpers.MoveModeFlying;
                    }
                }

                if (isFlying && !session.AppliedAltitudeForCurrentFlight)
                {
                    int flyAlt = cfg.FlyAltitude > 0 ? cfg.FlyAltitude : CultivoQuestCycleHelpers.DefaultFlyAltitude;
                    player.SetAltFly(flyAlt);
                    session.AppliedAltitudeForCurrentFlight = true;
                }
            }
            else if (isFlying && dist2D <= 50.0)
            {
                if (now >= session.NextFlyControlUtc)
                {
                    player.ToggleFlyState();
                    session.AppliedAltitudeForCurrentFlight = false;
                    session.NextFlyControlUtc = now.AddMilliseconds(2500);
                }
            }

            return false;
        }

        internal static bool EnsureGrounded(PlayerCore player, QuestCycleSession session, DateTime now, string logTag)
        {
            if (player == null || session == null)
                return true;

            if (player.MoveMode != CultivoQuestCycleHelpers.MoveModeFlying)
            {
                session.AppliedAltitudeForCurrentFlight = false;
                return true;
            }

            if (now >= session.NextFlyControlUtc)
            {
                player.ToggleFlyState();
                session.AppliedAltitudeForCurrentFlight = false;
                session.NextFlyControlUtc = now.AddMilliseconds(2500);
            }
            return player.MoveMode != CultivoQuestCycleHelpers.MoveModeFlying;
        }

        internal static bool ApproachNpcIfNeeded(
            PlayerCore player,
            QuestCycleSession session,
            DateTime now,
            float npcX,
            float npcY,
            float npcZ,
            bool useAutoPath,
            double maxDist = 5.5)
        {
            if (player == null || session == null)
                return false;

            double distNpc = CultivoNavigationBase.Dist3D(player.X, player.Y, player.Z, npcX, npcY, npcZ);
            if (distNpc <= maxDist)
                return false;

            if (player.NpcDialogIsOpen != 0)
                player.CloseNpcDialogWindow();

            if (NeedsMoveAutoPath(player, destChanged: false, now: now))
            {
                if (useAutoPath)
                    player.MoveAutoPath(npcX, npcY, npcZ);
                else
                    player.MoveSimple(npcX, npcZ);
            }

            return true;
        }
    }
}