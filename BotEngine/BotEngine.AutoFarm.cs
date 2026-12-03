using System;
using System.Collections.Generic;
using System.Linq;

namespace Full_Bot
{
    public partial class BotEngine
    {
        private const float LongTravelFlightThresholdMeters = 200f;
        private const float InitialArrivalThresholdMeters = 8f;
        private const float DefaultMeleeRangeMeters = 4.5f;
        private const float MaxLootDistanceMeters = 6.5f;
        private const float MoveDestinationChangedThresholdMeters = 1.5f;

        private const float StuckMinProgressMeters = 1.1f;
        private const double StuckCheckWindowSeconds = 2.0;
        private const int MaxUnstuckCircleSteps = 12;
        private const float UnstuckCircleRadiusMeters = 5.5f;
        private const int MaxStuckCyclesBeforeBlockingMob = 3;
        private const double BlockedTargetCooldownSeconds = 15.0;
        private const double MinSameDirectionAngleDeg = 45.0;

        private const uint MobEntityType = 6u;
        private const uint WorldDropTypeDropAlt = 1u;
        private const uint WorldDropTypeMatt = 2u;
        private const uint WorldDropTypeCoins = 3u;
        private const uint MoveModeFlying = 2u;
        private const double PostKillWaitSeconds = 1.2;

        private const double ReviveWaitEpOrItemSeconds = 6.0;
        private const double ReviveWaitToCitySeconds = 16.0;

        private int _battleMacroCursor = 0;
        private int _buffMacroCursor = 0;
        private bool _selfTargetedForBuff = false;

        private bool _hasArrivedAtInitialSpot = false;
        private bool _lastEnabledState = false;
        private DateTime _reviveWaitUntil = DateTime.MinValue;

        private bool _hadAliveTrackedMob = false;
        private float _lastTrackedMobX = 0f;
        private float _lastTrackedMobZ = 0f;

        private bool _hasKillSpot = false;
        private float _lastKillX = 0f;
        private float _lastKillZ = 0f;
        private DateTime _postKillWaitUntil = DateTime.MinValue;

        private float _lastMoveTargetX = 0f;
        private float _lastMoveTargetZ = 0f;
        private bool _hasLastMoveTarget = false;
        private DateTime _lastNavCommandAt = DateTime.MinValue;
        private DateTime _lastSkillCastAt = DateTime.MinValue;
        private DateTime _lastAutoAttackAt = DateTime.MinValue;
        private DateTime _lastPickupAt = DateTime.MinValue;

        private bool _isTrackingMovement = false;
        private float _moveSampleStartX = 0f;
        private float _moveSampleStartZ = 0f;
        private float _moveSampleTargetX = 0f;
        private float _moveSampleTargetZ = 0f;
        private DateTime _moveSampleStartedAt = DateTime.MinValue;

        private bool _isExecutingUnstuckCircle = false;
        private int _unstuckCircleDir = 1;
        private int _unstuckCircleStep = 0;
        private float _unstuckOriginX = 0f;
        private float _unstuckOriginZ = 0f;
        private float _stuckBlockerAngleRad = 0f;
        private bool _hasStuckBlockerAngle = false;
        private uint _stuckSuspectMobServerId = 0u;
        private int _stuckCyclesForCurrentMob = 0;
        private DateTime _lastUnstuckStepAt = DateTime.MinValue;

        private readonly Dictionary<uint, DateTime> _temporarilyBlockedMobs = new Dictionary<uint, DateTime>();

        private static bool IsCharacterDead(PlayerCore player)
        {
            if (player == null)
                return false;

            return player.HP == 0 && player.MP == 0;
        }

        private bool TryHandleDeathAndRevive(PlayerCore player, DateTime now)
        {
            if (!IsCharacterDead(player))
            {
                _reviveWaitUntil = DateTime.MinValue;
                return false;
            }

            _hadAliveTrackedMob = false;
            _isTrackingMovement = false;
            _isExecutingUnstuckCircle = false;
            _stuckCyclesForCurrentMob = 0;
            _stuckSuspectMobServerId = 0u;
            _hasKillSpot = false;
            _postKillWaitUntil = DateTime.MinValue;
            _selfTargetedForBuff = false;
            ResetMoveTracking();

            if (_reviveWaitUntil != DateTime.MinValue && now < _reviveWaitUntil)
                return true;

            if (!player.IsResurrectionDialogOpen())
                return true;

            ResurrectionButtonInfo preferred = player.GetPreferredResurrectionOption();
            if (preferred == null)
                return true;

            if (player.ReviveCharacter(preferred.Option))
            {
                double waitSeconds = preferred.Option == ResurrectionOption.ToCity
                    ? ReviveWaitToCitySeconds
                    : ReviveWaitEpOrItemSeconds;

                _reviveWaitUntil = now.AddSeconds(waitSeconds);
                _hasArrivedAtInitialSpot = false;
            }

            return true;
        }

        internal List<ushort> GetActiveBuffIconIdsOrdered(PlayerCore player)
        {
            var result = new List<ushort>();
            if (player == null)
                return result;

            var buffs = player.GetBuffs();
            if (buffs == null)
                return result;

            foreach (var b in buffs)
            {
                if (b != null && b.IconId != 0 && !result.Contains(b.IconId))
                    result.Add(b.IconId);
            }

            return result;
        }

        private void PruneExpiredBlockedMobs(DateTime now)
        {
            if (_temporarilyBlockedMobs.Count == 0)
                return;

            var expired = _temporarilyBlockedMobs
                .Where(kv => now >= kv.Value)
                .Select(kv => kv.Key)
                .ToList();

            foreach (uint id in expired)
                _temporarilyBlockedMobs.Remove(id);
        }

        private bool IsMobTemporarilyBlocked(uint serverId, DateTime now)
        {
            if (serverId == 0u)
                return false;

            DateTime until;
            if (_temporarilyBlockedMobs.TryGetValue(serverId, out until))
            {
                if (now < until)
                    return true;

                _temporarilyBlockedMobs.Remove(serverId);
            }
            return false;
        }

        private void ResetMovementStuckTracker(PlayerCore player, float destX, float destZ, DateTime now)
        {
            _isTrackingMovement = true;
            _moveSampleStartX = player.X;
            _moveSampleStartZ = player.Z;
            _moveSampleTargetX = destX;
            _moveSampleTargetZ = destZ;
            _moveSampleStartedAt = now;
        }

        private bool CheckAndHandleStuckMovement(PlayerCore player, float destX, float destZ, uint suspectMobServerId)
        {
            DateTime now = DateTime.UtcNow;
            PruneExpiredBlockedMobs(now);

            if (suspectMobServerId != _stuckSuspectMobServerId)
            {
                _stuckCyclesForCurrentMob = 0;
                _stuckSuspectMobServerId = suspectMobServerId;
            }

            if (_isExecutingUnstuckCircle)
            {
                if ((now - _lastUnstuckStepAt).TotalMilliseconds < 420)
                    return true;

                _lastUnstuckStepAt = now;
                _unstuckCircleStep++;

                if (_unstuckCircleStep == (MaxUnstuckCircleSteps / 2) + 1)
                {
                    _unstuckCircleDir = -_unstuckCircleDir;
                }

                if (_unstuckCircleStep > MaxUnstuckCircleSteps)
                {
                    _isExecutingUnstuckCircle = false;
                    _unstuckCircleStep = 0;
                    _unstuckCircleDir = -_unstuckCircleDir;
                    _isTrackingMovement = false;
                    _stuckCyclesForCurrentMob++;

                    if (suspectMobServerId != 0u && _stuckCyclesForCurrentMob >= MaxStuckCyclesBeforeBlockingMob)
                    {
                        _temporarilyBlockedMobs[suspectMobServerId] = now.AddSeconds(BlockedTargetCooldownSeconds);
                        _stuckCyclesForCurrentMob = 0;
                        if (player.TargetId == suspectMobServerId)
                            player.SelectTargetById(0u);
                    }

                    ResetMoveTracking();
                    return false;
                }

                double angleStep = (2.0 * Math.PI / MaxUnstuckCircleSteps) * _unstuckCircleStep * _unstuckCircleDir;
                float circleX = _unstuckOriginX + (float)(Math.Cos(angleStep) * UnstuckCircleRadiusMeters);
                float circleZ = _unstuckOriginZ + (float)(Math.Sin(angleStep) * UnstuckCircleRadiusMeters);

                if (player.MoveMode == MoveModeFlying)
                    player.MoveNavigate(circleX, circleZ, CharConfig != null ? CharConfig.FlyAltitude : 15);
                else
                    player.Movement.MoveTo(circleX, player.Y, circleZ, flyMode: 0u);

                return true;
            }

            if (!_isTrackingMovement)
            {
                ResetMovementStuckTracker(player, destX, destZ, now);
                return false;
            }

            double elapsedSec = (now - _moveSampleStartedAt).TotalSeconds;
            if (elapsedSec < StuckCheckWindowSeconds)
                return false;

            float playerMovedDistance = Distance2D(_moveSampleStartX, _moveSampleStartZ, player.X, player.Z);
            float targetMovedDistance = Distance2D(_moveSampleTargetX, _moveSampleTargetZ, destX, destZ);

            if (playerMovedDistance >= StuckMinProgressMeters || (suspectMobServerId != 0u && targetMovedDistance >= 2.5f && playerMovedDistance >= 0.6f))
            {
                ResetMovementStuckTracker(player, destX, destZ, now);
                return false;
            }

            _isExecutingUnstuckCircle = true;
            _unstuckCircleStep = 1;
            _unstuckCircleDir = -_unstuckCircleDir;
            _unstuckOriginX = player.X;
            _unstuckOriginZ = player.Z;
            _lastUnstuckStepAt = now;

            double dx = destX - player.X;
            double dz = destZ - player.Z;
            if (Math.Abs(dx) > 0.001 || Math.Abs(dz) > 0.001)
            {
                _stuckBlockerAngleRad = (float)Math.Atan2(dz, dx);
                _hasStuckBlockerAngle = true;
            }

            double firstAngle = 2.0 * Math.PI / MaxUnstuckCircleSteps * _unstuckCircleDir;
            float firstX = _unstuckOriginX + (float)(Math.Cos(firstAngle) * UnstuckCircleRadiusMeters);
            float firstZ = _unstuckOriginZ + (float)(Math.Sin(firstAngle) * UnstuckCircleRadiusMeters);

            if (player.MoveMode == MoveModeFlying)
                player.MoveNavigate(firstX, firstZ, CharConfig != null ? CharConfig.FlyAltitude : 15);
            else
                player.Movement.MoveTo(firstX, player.Y, firstZ, flyMode: 0u);

            return true;
        }

        private bool IsMobInSameBlockedDirection(PlayerCore player, WorldEntityInfo mob)
        {
            if (!_hasStuckBlockerAngle || player == null || mob == null)
                return false;

            double dx = mob.X - player.X;
            double dz = mob.Z - player.Z;
            if (Math.Abs(dx) <= 0.001 && Math.Abs(dz) <= 0.001)
                return false;

            float mobAngleRad = (float)Math.Atan2(dz, dx);
            double diffRad = Math.Atan2(Math.Sin(mobAngleRad - _stuckBlockerAngleRad), Math.Cos(mobAngleRad - _stuckBlockerAngleRad));
            double diffDeg = Math.Abs(diffRad * (180.0 / Math.PI));

            return diffDeg < MinSameDirectionAngleDeg;
        }
        partial void PulseAutoFarme(PlayerSession session)
        {
            var player = session != null ? session.Player : null;
            var cfg = CharConfig;
            if (player == null || cfg == null || player.Base == 0u)
                return;

            cfg.Normalize();
            DateTime now = DateTime.UtcNow;
            PruneExpiredBlockedMobs(now);

            if (IsEnabled && !_lastEnabledState)
            {
                _hasArrivedAtInitialSpot = false;
                _hasKillSpot = false;
                _hadAliveTrackedMob = false;
                _isExecutingUnstuckCircle = false;
                _isTrackingMovement = false;
                _stuckCyclesForCurrentMob = 0;
                _stuckSuspectMobServerId = 0u;
                _postKillWaitUntil = DateTime.MinValue;
                _reviveWaitUntil = DateTime.MinValue;
                _selfTargetedForBuff = false;
                _temporarilyBlockedMobs.Clear();
                ResetMoveTracking();
            }
            _lastEnabledState = IsEnabled;

            if (TryHandleDeathAndRevive(player, now))
                return;

            if (_isExecutingUnstuckCircle)
            {
                CheckAndHandleStuckMovement(player, cfg.FarmX, cfg.FarmZ, _stuckSuspectMobServerId);
                return;
            }

            float distToFarm = Distance2D(player.X, player.Z, cfg.FarmX, cfg.FarmZ);
            List<WorldEntityInfo> nearbyMobs = player.GetNearbyMobs() ?? new List<WorldEntityInfo>();
            WorldEntityInfo candidateMob = PickNextAllowedMob(player, cfg, nearbyMobs, now);
           
            // 1. Navegação inicial até o centro do local (acima de 200m vai voando/navegando; até 200m vai a pé)
            if (!_hasArrivedAtInitialSpot && distToFarm > InitialArrivalThresholdMeters)
            {
                if (CheckAndHandleStuckMovement(player, cfg.FarmX, cfg.FarmZ, 0u))
                    return;

                NavigateToFarmSpot(player, cfg, distToFarm);
                return;
            }

            // Só ao chegar perto do centro (<= 8m) cancela o voo e marca chegada
            if (!_hasArrivedAtInitialSpot && distToFarm <= InitialArrivalThresholdMeters)
            {
                if (player.MoveMode == MoveModeFlying)
                {
                    if ((now - _lastNavCommandAt).TotalMilliseconds >= 800)
                    {
                        player.ToggleFlyState();
                        _lastNavCommandAt = now;
                    }
                    return;
                }

                _hasArrivedAtInitialSpot = true;
                ResetMoveTracking();
            }

            // 2. Buffs: dá target em si mesmo, buffa e ao terminar/castar limpa o target (0)
            if (!_hadAliveTrackedMob && TryRunMissingBuffs(player, cfg))
                return;

            // 3. Verifica alvo atual (Type == 6)
            uint currentTargetId = player.TargetId;
            WorldEntityInfo trackedMob = currentTargetId != 0u
                ? nearbyMobs.FirstOrDefault(m => m != null && m.ServerId == currentTargetId && m.Type == MobEntityType)
                : null;

            if (trackedMob != null && !trackedMob.IsDead && !IsMobTemporarilyBlocked(trackedMob.ServerId, now))
            {
                _postKillWaitUntil = DateTime.MinValue;
                _hasKillSpot = false;
                _hadAliveTrackedMob = true;
                _lastTrackedMobX = trackedMob.X;
                _lastTrackedMobZ = trackedMob.Z;
                EngageMob(player, cfg, trackedMob);
                return;
            }

            if (_hadAliveTrackedMob && (trackedMob == null || trackedMob.IsDead))
            {
                _hadAliveTrackedMob = false;
                _isTrackingMovement = false;
                _stuckCyclesForCurrentMob = 0;
                _hasKillSpot = true;
                _lastKillX = trackedMob != null && (trackedMob.X != 0f || trackedMob.Z != 0f)
                    ? trackedMob.X
                    : (_lastTrackedMobX != 0f || _lastTrackedMobZ != 0f ? _lastTrackedMobX : player.X);
                _lastKillZ = trackedMob != null && (trackedMob.X != 0f || trackedMob.Z != 0f)
                    ? trackedMob.Z
                    : (_lastTrackedMobX != 0f || _lastTrackedMobZ != 0f ? _lastTrackedMobZ : player.Z);
                _postKillWaitUntil = now.AddSeconds(PostKillWaitSeconds);
                ResetMoveTracking();
                return;
            }

            if (_postKillWaitUntil != DateTime.MinValue)
            {
                if (now < _postKillWaitUntil)
                    return;

                _postKillWaitUntil = DateTime.MinValue;

                if (TryCollectDropsNearKillSpot(player, cfg))
                    return;

                var nextTarget = currentTargetId != 0u
                    ? nearbyMobs.FirstOrDefault(m =>
                        m != null && m.ServerId == currentTargetId && m.Type == MobEntityType && !m.IsDead && !IsMobTemporarilyBlocked(m.ServerId, now))
                    : null;

                if (nextTarget != null)
                {
                    _hasKillSpot = false;
                    _hadAliveTrackedMob = true;
                    _lastTrackedMobX = nextTarget.X;
                    _lastTrackedMobZ = nextTarget.Z;
                    EngageMob(player, cfg, nextTarget);
                    return;
                }
            }

            if ((trackedMob == null || trackedMob.IsDead) && TryCollectDropsNearKillSpot(player, cfg))
                return;

            // 4. Seleciona próximo mob (Type == 6)
            if (candidateMob != null)
            {
                _hasKillSpot = false;
                _hadAliveTrackedMob = true;
                _lastTrackedMobX = candidateMob.X;
                _lastTrackedMobZ = candidateMob.Z;
                EngageMob(player, cfg, candidateMob);
                return;
            }

            // 5. Retorna ao ponto inicial se "Manter no raio" estiver marcado e estiver fora do raio
            if (cfg.KeepInRadius && distToFarm > cfg.StayRadius)
            {
                if (CheckAndHandleStuckMovement(player, cfg.FarmX, cfg.FarmZ, 0u))
                    return;

                MoveGroundToPoint(player, cfg.FarmX, cfg.FarmZ, minIntervalMs: 1200);
            }
        }

        private void NavigateToFarmSpot(PlayerCore player, CharBotConfig cfg, float distToFarm)
        {
            DateTime now = DateTime.UtcNow;

            if (distToFarm > LongTravelFlightThresholdMeters)
            {
                if ((now - _lastNavCommandAt).TotalMilliseconds < 1500)
                    return;

                _lastMoveTargetX = cfg.FarmX;
                _lastMoveTargetZ = cfg.FarmZ;
                _hasLastMoveTarget = true;
                _lastNavCommandAt = now;

                player.MoveNavigate(cfg.FarmX, cfg.FarmZ, cfg.FlyAltitude);
                return;
            }

            // Se já estiver voando abaixo de 200m, continua navegando até chegar ao centro (<= 8m)
            if (player.MoveMode == MoveModeFlying)
            {
                if ((now - _lastNavCommandAt).TotalMilliseconds < 1500)
                    return;

                _lastMoveTargetX = cfg.FarmX;
                _lastMoveTargetZ = cfg.FarmZ;
                _hasLastMoveTarget = true;
                _lastNavCommandAt = now;

                player.MoveNavigate(cfg.FarmX, cfg.FarmZ, cfg.FlyAltitude);
                return;
            }

            MoveGroundToPoint(player, cfg.FarmX, cfg.FarmZ, minIntervalMs: 1100);
        }

        private void MoveGroundToPoint(PlayerCore player, float x, float z, int minIntervalMs)
        {
            DateTime now = DateTime.UtcNow;
            bool destChanged = !_hasLastMoveTarget ||
                               Distance2D(_lastMoveTargetX, _lastMoveTargetZ, x, z) > MoveDestinationChangedThresholdMeters;

            if (!destChanged && (now - _lastNavCommandAt).TotalMilliseconds < minIntervalMs)
                return;

            _lastMoveTargetX = x;
            _lastMoveTargetZ = z;
            _hasLastMoveTarget = true;
            _lastNavCommandAt = now;

            player.Movement.MoveTo(x, player.Y, z, flyMode: 0u);
        }

        private void ResetMoveTracking()
        {
            _hasLastMoveTarget = false;
            _isTrackingMovement = false;
        }

        private bool TryRunMissingBuffs(PlayerCore player, CharBotConfig cfg)
        {
            if (string.IsNullOrWhiteSpace(cfg.BuffMacroName))
            {
                ClearSelfBuffTargetIfNeeded(player);
                return false;
            }

            var buffMacro = cfg.SkillMacros.FirstOrDefault(m =>
                string.Equals(m.Name, cfg.BuffMacroName, StringComparison.OrdinalIgnoreCase));

            if (buffMacro == null || buffMacro.SkillIds.Count == 0)
            {
                ClearSelfBuffTargetIfNeeded(player);
                return false;
            }

            var activeIconIds = new HashSet<ushort>(GetActiveBuffIconIdsOrdered(player));
            var assocBySkill = cfg.BuffIconAssociations.ToDictionary(a => a.SkillId, a => a.IconId);

            int total = buffMacro.SkillIds.Count;
            for (int offset = 0; offset < total; offset++)
            {
                int idx = (_buffMacroCursor + offset) % total;
                uint skillId = buffMacro.SkillIds[idx];

                ushort expectedIconId;
                if (assocBySkill.TryGetValue(skillId, out expectedIconId) && expectedIconId != 0)
                {
                    if (activeIconIds.Contains(expectedIconId))
                        continue;
                }

                if (!player.CanUseSkill(skillId))
                    continue;

                if (player.Id != 0u && player.TargetId != player.Id)
                {
                    player.SelectTargetById(player.Id);
                    _selfTargetedForBuff = true;
                    return true;
                }

                if ((DateTime.UtcNow - _lastSkillCastAt).TotalMilliseconds >= 350)
                {
                    player.UseSkillOrBuff(skillId);
                    _lastSkillCastAt = DateTime.UtcNow;
                    _buffMacroCursor = (idx + 1) % total;

                    ClearSelfBuffTargetIfNeeded(player);
                    return true;
                }

                return true;
            }

            ClearSelfBuffTargetIfNeeded(player);
            return false;
        }

        private void ClearSelfBuffTargetIfNeeded(PlayerCore player)
        {
            if (!_selfTargetedForBuff)
                return;

            _selfTargetedForBuff = false;
            if (player != null && player.Id != 0u && player.TargetId == player.Id)
            {
                player.SelectTargetById(0u);
            }
        }

        private void EngageMob(PlayerCore player, CharBotConfig cfg, WorldEntityInfo mob)
        {
            if (mob == null || mob.IsDead || mob.Type != MobEntityType || mob.ServerId == 0u)
                return;

            _selfTargetedForBuff = false;

            if (player.TargetId != mob.ServerId)
            {
                player.SelectTargetById(mob.ServerId);
            }

            float distToMob = Distance2D(player.X, player.Z, mob.X, mob.Z);

            uint chosenSkillId = 0u;
            int chosenIndex = -1;

            var battleMacro = !string.IsNullOrWhiteSpace(cfg.BattleMacroName)
                ? cfg.SkillMacros.FirstOrDefault(m => string.Equals(m.Name, cfg.BattleMacroName, StringComparison.OrdinalIgnoreCase))
                : null;

            if (battleMacro != null && battleMacro.SkillIds.Count > 0)
            {
                int count = battleMacro.SkillIds.Count;
                for (int i = 0; i < count; i++)
                {
                    int candidateIdx = (_battleMacroCursor + i) % count;
                    uint sId = battleMacro.SkillIds[candidateIdx];
                    if (sId == 0u || !player.CanUseSkill(sId))
                        continue;

                    float skillRange = player.GetSkillRange(sId);
                    float neededRange = skillRange > 0.1f
                        ? Math.Max(DefaultMeleeRangeMeters, skillRange - 0.5f)
                        : DefaultMeleeRangeMeters;

                    if (distToMob <= neededRange)
                    {
                        chosenSkillId = sId;
                        chosenIndex = candidateIdx;
                        break;
                    }

                    if (chosenSkillId == 0u)
                    {
                        chosenSkillId = sId;
                        chosenIndex = candidateIdx;
                    }
                }
            }

            bool inRange = EnsureWithinSkillRange(player, chosenSkillId, mob.X, mob.Z, mob.ServerId);
            if (!inRange)
                return;

            ResetMoveTracking();
            _hasStuckBlockerAngle = false;
            _stuckCyclesForCurrentMob = 0;

            if (chosenSkillId != 0u && (DateTime.UtcNow - _lastSkillCastAt).TotalMilliseconds >= 300)
            {
                if (player.UseSkillOrBuff(chosenSkillId, targetDistance: distToMob))
                {
                    _lastSkillCastAt = DateTime.UtcNow;
                    if (battleMacro != null && battleMacro.SkillIds.Count > 0 && chosenIndex >= 0)
                        _battleMacroCursor = (chosenIndex + 1) % battleMacro.SkillIds.Count;
                }
            }

            if (cfg.AutoAttackEnabled && (DateTime.UtcNow - _lastAutoAttackAt).TotalMilliseconds >= 600)
            {
                player.AttackCurrentTarget();
                _lastAutoAttackAt = DateTime.UtcNow;
            }
        }

        private bool EnsureWithinSkillRange(PlayerCore player, uint skillId, float targetX, float targetZ, uint suspectMobServerId)
        {
            float distToTarget = Distance2D(player.X, player.Z, targetX, targetZ);

            float skillRange = skillId != 0u ? player.GetSkillRange(skillId) : 0f;
            float requiredRange = skillRange > 0.1f
                ? Math.Max(DefaultMeleeRangeMeters, skillRange - 0.5f)
                : DefaultMeleeRangeMeters;

            if (distToTarget > requiredRange)
            {
                if (CheckAndHandleStuckMovement(player, targetX, targetZ, suspectMobServerId))
                    return false;

                MoveGroundToPoint(player, targetX, targetZ, minIntervalMs: 900);
                return false;
            }

            _isTrackingMovement = false;
            return true;
        }

        private bool IsDropWithinLootRange(PlayerCore player, DropItemInfo drop)
        {
            if (drop == null)
                return false;

            if (drop.Distance > 0f && drop.Distance <= MaxLootDistanceMeters)
                return true;

            bool hasCoords = drop.X != 0f || drop.Z != 0f;
            if (hasCoords && _hasKillSpot && Distance2D(drop.X, drop.Z, _lastKillX, _lastKillZ) <= MaxLootDistanceMeters)
                return true;

            if (hasCoords && player != null && Distance2D(drop.X, drop.Z, player.X, player.Z) <= MaxLootDistanceMeters)
                return true;

            return false;
        }

        private bool TryCollectDropsNearKillSpot(PlayerCore player, CharBotConfig cfg)
        {
            var drops = player.GetNearbyMatts();
            if (drops == null || drops.Count == 0)
                return false;

            bool itemFilterEmpty = cfg.AllowedItemIds == null || cfg.AllowedItemIds.Count == 0;
            var allowedSet = new HashSet<uint>(cfg.AllowedItemIds ?? new List<uint>());

            var eligibleDrops = drops
                .Where(d => d != null && d.ServerId != 0u)
                .Where(d => IsDropWithinLootRange(player, d))
                .Where(d => IsDropAllowed(d, cfg, allowedSet, itemFilterEmpty))
                .OrderBy(d => d.Distance > 0f ? d.Distance : Distance2D(d.X, d.Z, player.X, player.Z))
                .ToList();

            if (eligibleDrops.Count == 0)
                return false;

            if ((DateTime.UtcNow - _lastPickupAt).TotalMilliseconds < 350)
                return true;

            DropItemInfo drop = eligibleDrops[0];
            uint nativeIsMatParam = ResolvePickupIsMatType(drop);

            player.CollectGroundItem(drop.ServerId, nativeIsMatParam);
            _lastPickupAt = DateTime.UtcNow;
            return true;
        }

        private static bool IsDropAllowed(
            DropItemInfo drop,
            CharBotConfig cfg,
            HashSet<uint> allowedSet,
            bool itemFilterEmpty)
        {
            if (drop == null)
                return false;

            bool isCoin = drop.Type == WorldDropTypeCoins;
            bool isMatt = drop.Type == WorldDropTypeMatt;
            bool isDropType = drop.Type == 0u || drop.Type == WorldDropTypeDropAlt;
            bool isInAllowedList = drop.ItemId != 0u && allowedSet.Contains(drop.ItemId);

            if (isMatt)
                return isInAllowedList;

            if (isInAllowedList)
                return true;

            if (isCoin)
            {
                if (cfg.LootMode == LootPickupMode.AllowedListOnly)
                    return false;

                return cfg.PickupCoins;
            }

            if (isDropType && cfg.LootMode == LootPickupMode.AllExceptUnlistedMatts)
                return itemFilterEmpty;

            return false;
        }

        private static uint ResolvePickupIsMatType(DropItemInfo drop)
        {
            return PickupItem.TypeDrop;
        }

        private WorldEntityInfo PickNextAllowedMob(PlayerCore player, CharBotConfig cfg, List<WorldEntityInfo> nearbyMobs, DateTime now)
        {
            if (nearbyMobs == null || nearbyMobs.Count == 0)
                return null;

            bool mobFilterEmpty = cfg.AllowedMobIds == null || cfg.AllowedMobIds.Count == 0;
            var allowedMobIds = new HashSet<uint>(cfg.AllowedMobIds ?? new List<uint>());

            var baseCandidates = nearbyMobs
                .Where(m => m != null && !m.IsDead && m.Type == MobEntityType && m.ServerId != 0u)
                .Where(m => !IsMobTemporarilyBlocked(m.ServerId, now))
                .Where(m => mobFilterEmpty || allowedMobIds.Contains(m.TemplateId))
                .Where(m => !cfg.KeepInRadius || Distance2D(m.X, m.Z, cfg.FarmX, cfg.FarmZ) <= cfg.StayRadius)
                .ToList();

            if (baseCandidates.Count == 0)
                return null;

            if (_hasStuckBlockerAngle)
            {
                var offDirection = baseCandidates
                    .Where(m => !IsMobInSameBlockedDirection(player, m))
                    .OrderBy(m => Distance2D(player.X, player.Z, m.X, m.Z))
                    .FirstOrDefault();

                if (offDirection != null)
                    return offDirection;
            }

            return baseCandidates
                .OrderBy(m => Distance2D(player.X, player.Z, m.X, m.Z))
                .FirstOrDefault();
        }

        private static float Distance2D(float x1, float z1, float x2, float z2)
        {
            float dx = x2 - x1;
            float dz = z2 - z1;
            return (float)Math.Sqrt((dx * dx) + (dz * dz));
        }
    }
}