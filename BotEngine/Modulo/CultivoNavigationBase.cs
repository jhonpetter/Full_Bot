using Full_Bot.Config;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace Full_Bot
{
    public sealed class NavigationTarget
    {
        public bool IsTurnIn { get; set; }
        public uint QuestId { get; set; }
        public uint LookupId { get; set; }
        public string TargetName { get; set; }
        public string Map { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public double Distance { get; set; }

        public string BuildKey()
        {
            return $"{(IsTurnIn ? "T" : "P")}:{QuestId}:{LookupId}:{X:F1}:{Y:F1}:{Z:F1}";
        }
    }

    public sealed class NavMovementState
    {
        public string CurrentTargetKey { get; set; }
        public double LastDistance { get; set; } = double.MaxValue;
        public bool HasPreviousTargetPos { get; set; }
        public float PrevTargetX { get; set; }
        public float PrevTargetY { get; set; }
        public float PrevTargetZ { get; set; }
        public readonly HashSet<string> CompletedKeys = new HashSet<string>();

        public void ResetCurrentTarget()
        {
            CurrentTargetKey = null;
            LastDistance = double.MaxValue;
            HasPreviousTargetPos = false;
            PrevTargetX = 0f;
            PrevTargetY = 0f;
            PrevTargetZ = 0f;
        }
    }

    public enum NavigationStepStatus
    {
        InvalidPlayer,
        NoTarget,
        Moving,
        Arrived
    }

    public static class CultivoNavigationBase
    {
        private enum MoveToTargetStep
        {
            Arrived,
            KeepMoving,
            CallAutoPath
        }

        private const double PositionDeltaEpsilon3D = 0.5;

        private static readonly Dictionary<uint, NavMovementState> _states = new Dictionary<uint, NavMovementState>();
        private static CoordsService _coordsService;

        public static void Log(string msg)
        {
            Debug.WriteLine(msg);
            Trace.WriteLine(msg);
        }

        public static CoordsService GetCoordsService()
        {
            if (_coordsService == null)
            {
                _coordsService = new CoordsService();
                Log($"[NavBase] CoordsService carregado: {_coordsService.TotalRecords} registros em {_coordsService.ConfigFolderPath}");
            }
            return _coordsService;
        }

        public static NavMovementState GetState(PlayerCore player)
        {
            uint key = player != null && player.Id != 0u ? player.Id : (player?.Base ?? 0u);
            if (!_states.TryGetValue(key, out var state))
            {
                state = new NavMovementState();
                _states[key] = state;
            }
            return state;
        }

        public static void ResolveQuestTargets(
            PlayerCore player,
            uint questId,
            uint lookupId,
            bool isTurnIn,
            List<NavigationTarget> output)
        {
            if (player == null || lookupId == 0u || output == null)
                return;

            var coords = GetCoordsService();
            var matches = coords.FindById(unchecked((int)lookupId));
            if (matches != null && matches.Length > 0)
            {
                foreach (var m in matches)
                {
                    output.Add(new NavigationTarget
                    {
                        IsTurnIn = isTurnIn,
                        QuestId = questId,
                        LookupId = lookupId,
                        TargetName = $"{m.SourceTag}:{m.Map}",
                        Map = m.Map,
                        X = m.X,
                        Y = m.Y,
                        Z = m.Z,
                        Distance = Dist3D(player.X, player.Y, player.Z, m.X, m.Y, m.Z)
                    });
                }
                return;
            }

            var nearbyNpcs = player.GetNearbyNpcs();
            if (nearbyNpcs != null)
            {
                var nearby = nearbyNpcs.FirstOrDefault(n => n != null && (n.TemplateId == lookupId || n.ServerId == lookupId));
                if (nearby != null)
                {
                    output.Add(new NavigationTarget
                    {
                        IsTurnIn = isTurnIn,
                        QuestId = questId,
                        LookupId = lookupId,
                        TargetName = nearby.Name ?? "NearbyNpc",
                        Map = "nearby",
                        X = nearby.X,
                        Y = nearby.Y,
                        Z = nearby.Z,
                        Distance = Dist3D(player.X, player.Y, player.Z, nearby.X, nearby.Y, nearby.Z)
                    });
                }
            }
        }

        public static NavigationStepStatus MoveToTarget(
            PlayerCore player,
            CharBotConfig cfg,
            NavMovementState state,
            NavigationTarget target,
            string logPrefix,
            bool passQuestAndNpcIds = false,
            double arrivalRadius = 5.0)
        {
            if (player == null || player.Base == 0u)
                return NavigationStepStatus.InvalidPlayer;

            if (target == null)
                return NavigationStepStatus.NoTarget;

            state = state ?? GetState(player);

            double dist3D = Dist3D(player.X, player.Y, player.Z, target.X, target.Y, target.Z);
            target.Distance = dist3D;

            string key = target.BuildKey();
            if (state.CurrentTargetKey != key)
            {
                state.CurrentTargetKey = key;
                state.ResetCurrentTarget();
                state.CurrentTargetKey = key;
            }

            bool positionChangedFromPrevTick = !state.HasPreviousTargetPos ||
                Dist3D(state.PrevTargetX, state.PrevTargetY, state.PrevTargetZ, target.X, target.Y, target.Z) >= PositionDeltaEpsilon3D;

            state.HasPreviousTargetPos = true;
            state.PrevTargetX = target.X;
            state.PrevTargetY = target.Y;
            state.PrevTargetZ = target.Z;
            state.LastDistance = dist3D;

            bool isIdle = player.Idle == 1u;

            MoveToTargetStep step;
            if (dist3D <= arrivalRadius)
                step = MoveToTargetStep.Arrived;
            else if (positionChangedFromPrevTick || isIdle)
                step = MoveToTargetStep.CallAutoPath;
            else
                step = MoveToTargetStep.KeepMoving;

            switch (step)
            {
                case MoveToTargetStep.Arrived:
                    {
                        Log($"{logPrefix} CHEGOU -> Quest={target.QuestId} ID={target.LookupId} ({target.TargetName}) | Dist3D={dist3D:F1}m | DialogOpen={player.NpcDialogIsOpen == 1u}");
                        return NavigationStepStatus.Arrived;
                    }

                case MoveToTargetStep.KeepMoving:
                    {
                        Log($"{logPrefix} Em deslocamento -> Quest={target.QuestId} ID={target.LookupId} ({target.TargetName}) | Dist3D={dist3D:F1}m | Idle={player.Idle}");
                        return NavigationStepStatus.Moving;
                    }

                case MoveToTargetStep.CallAutoPath:
                    {
                        bool hasFlyer = (player.GetEquippedItemsDetailed() ?? new List<EquippedItemInfo>())
                            .Any(eq => eq != null && eq.SlotType == EquippedSlotType.Flyer && eq.ItemId > 0u);
                        int flyAlt = cfg?.FlyAltitude ?? 50;

                        string motivo = positionChangedFromPrevTick ? "PosMudou" : "Idle==1";
                        uint autoPathNpcId = passQuestAndNpcIds ? target.LookupId : 0u;
                        uint autoPathQuestId = passQuestAndNpcIds ? target.QuestId : 0u;

                        if (hasFlyer)
                        {
                            if (player.MoveMode != 2u)
                                player.ToggleFlyState();

                            int targetAltitude = target.Y > player.Y ? (int)Math.Ceiling(target.Y) : flyAlt;
                            player.MoveNavigate(target.X, target.Z, targetAltitude);
                            Log($"{logPrefix} DISPARO Voo ({motivo}) -> Quest={target.QuestId} ID={target.LookupId} Pos=({target.X:F1}, {target.Y:F1}, {target.Z:F1}) Alt={targetAltitude} Dist3D={dist3D:F1}m");
                        }
                        else
                        {
                            player.MoveAutoPath(target.X, target.Y, target.Z, autoPathNpcId, autoPathQuestId);
                            Log($"{logPrefix} DISPARO AutoPath ({motivo}) -> Quest={target.QuestId} ID={target.LookupId} Pos=({target.X:F1}, {target.Y:F1}, {target.Z:F1}) Dist3D={dist3D:F1}m [npcId={autoPathNpcId}, questId={autoPathQuestId}]");
                        }

                        return NavigationStepStatus.Moving;
                    }

                default:
                    return NavigationStepStatus.Moving;
            }
        }

        public static double Dist3D(float x1, float y1, float z1, float x2, float y2, float z2)
        {
            double dx = x1 - x2;
            double dy = y1 - y2;
            double dz = z1 - z2;
            return Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
        }
    }
}