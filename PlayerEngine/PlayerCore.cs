using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Full_Bot
{
    public partial class PlayerCore
    {
        private readonly MemoryProcess _mem;
        private readonly AsmRunner _asm;

        private PlayerBuffs _buffs;
        private PlayerFriends _friends;
        private PlayerInventory _inventory;
        private PartyCore _partyCore;
        private PlayerPets _pets;
        private PlayerSkills _skills;
        private WorldEntities _world;
        private TasksQuestActive _activeQuests;
        private TasksQuestNews _newsQuests;

        public PlayerCore(MemoryProcess mem, AsmRunner asm)
        {
            _mem = mem ?? throw new ArgumentNullException(nameof(mem));
            _asm = asm ?? throw new ArgumentNullException(nameof(asm));
        }

        public void AttachModules(
            PlayerBuffs buffs = null,
            PlayerFriends friends = null,
            PlayerInventory inventory = null,
            PartyCore partyCore = null,
            PlayerPets pets = null,
            PlayerSkills skills = null,
            WorldEntities world = null,
            TasksQuestActive activeQuests = null,
            TasksQuestNews newsQuests = null)
        {
            _buffs = buffs ?? _buffs;
            _friends = friends ?? _friends;
            _inventory = inventory ?? _inventory;
            _partyCore = partyCore ?? _partyCore;
            _pets = pets ?? _pets;
            _skills = skills ?? _skills;
            _world = world ?? _world;
            _activeQuests = activeQuests ?? _activeQuests;
            _newsQuests = newsQuests ?? _newsQuests;
        }

        public uint Base
        {
            get
            {
                var playerNode = _mem.GetNode("player_struct");
                if (playerNode != null)
                {
                    var offs = playerNode.GetOffsetsUInt();
                    if (offs.Length > 0)
                        return _mem.ResolvePointer(_mem.GetNodeBaseAddress(playerNode), offs);
                }

                var baseNode = _mem.GetNode("base_address") ?? _mem.GetNode("base_ptr_raw");
                uint baseAddr = _mem.GetNodeBaseAddress(baseNode);
                if (baseAddr == 0u) return 0u;

                uint gameRunOff = _mem.GetFirstLocalOffset("struct_base");
                uint hostPlayerOff = _mem.GetFirstLocalOffset("player_struct");
                if (gameRunOff == 0u && hostPlayerOff == 0u) return 0u;

                return _mem.ResolvePointer(baseAddr, gameRunOff, hostPlayerOff);
            }
        }

        // --- ATRIBUTOS VITAIS ---
        public string Name
        {
            get
            {
                int pid = _mem.Process != null ? _mem.Process.Id : 0;
                uint pBase = Base;
                if (pBase == 0) return pid > 0 ? $"PID: {pid} (Deslogado)" : "Deslogado";

                string n = _mem.ReadUnicodeStringByNode("player_name", 32);
                if (string.IsNullOrWhiteSpace(n))
                    return pid > 0 ? $"PID: {pid}" : "Sem Nome";

                return n;
            }
        }

        public string CurrentRegionName => _mem.ReadUnicodeStringByNode("current_location", 64);

        public uint Id => _mem.ReadUIntFromNodeAtBase(Base, "player_id");
        public uint CharClass => _mem.ReadUIntFromNodeAtBase(Base, "player_class");
        public uint Level => _mem.ReadUIntFromNodeAtBase(Base, "player_level");
        public uint HP => _mem.ReadUIntFromNodeAtBase(Base, "player_hp");
        public uint HPMax => _mem.ReadUIntFromNodeAtBase(Base, "player_hp_max");
        public uint MP => _mem.ReadUIntFromNodeAtBase(Base, "player_mp");
        public uint MPMax => _mem.ReadUIntFromNodeAtBase(Base, "player_mp_max");
        public uint DefFisica => _mem.ReadUIntFromNodeAtBase(Base, "player_phys_def");
        public ushort Idle => _mem.ReadUShortFromNodeAtBase(Base, "player_idle");
        public ushort ActionsCount => _mem.ReadUShortFromNodeAtBase(Base, "player_actions_count");
        public uint LoggedTime => _mem.ReadUIntFromNodeAtBase(Base, "player_logged_time");
        public uint MoveMode => _mem.ReadUIntFromNodeAtBase(Base, "player_move_mode");
        public float SpeedWalk => _mem.ReadFloatFromNodeAtBase(Base, "player_speed_walk");
        public float SpeedSwim => _mem.ReadFloatFromNodeAtBase(Base, "player_speed_swim");
        public float SpeedFly => _mem.ReadFloatFromNodeAtBase(Base, "player_speed_fly");
        public uint AvailablePoints => _mem.ReadUIntFromNodeAtBase(Base, "player_points_disponible");
        public uint NpcDialogIsOpen => _mem.ReadUIntFromNodeAtBase(Base, "player_dialog_open");
        public uint PointsCon => _mem.ReadUIntFromNodeAtBase(Base, "player_points_con");
        public uint PointsInt => _mem.ReadUIntFromNodeAtBase(Base, "player_points_int");
        public uint PointsFor => _mem.ReadUIntFromNodeAtBase(Base, "player_points_for");
        public uint PointsDes => _mem.ReadUIntFromNodeAtBase(Base, "player_points_des");
        public uint ResurrectionScrollState => _mem.ReadUIntFromNodeAtBase(Base, "player_can_use_pergresurrection");

        // --- COORDENADAS NATIVAS BRUTAS ---
        public float X => _mem.ReadFloatFromNodeAtBase(Base, "player_pos_x");
        public float Y => _mem.ReadFloatFromNodeAtBase(Base, "player_pos_y");
        public float Z => _mem.ReadFloatFromNodeAtBase(Base, "player_pos_z");

        public static float ToDisplayX(float rawX) => (rawX / 10f) + 400f;
        public static float ToDisplayY(float rawY) => rawY / 10f;
        public static float ToDisplayZ(float rawZ) => (rawZ / 10f) + 550f;

        // --- ACESSO UNIFICADO AOS MÓDULOS DO PLAYER ---
        public List<ActiveQuestInfo> GetActiveQuests()
            => _activeQuests?.GetActiveQuestTree() ?? new List<ActiveQuestInfo>();

        public List<ActiveQuestInfo> GetAllActiveQuestsFlat()
            => _activeQuests?.GetActiveQuests() ?? new List<ActiveQuestInfo>();

        public List<AvailableQuestInfo> GetNewsQuests(int maxEntries = 60)
            => _newsQuests?.GetAvailableQuests(maxEntries) ?? new List<AvailableQuestInfo>();

        public List<FriendInfo> GetFriends()
            => _friends?.GetFriends() ?? new List<FriendInfo>();

        public bool IsInParty()
            => _partyCore != null && _partyCore.IsInParty();

        public List<PartyMemberInfo> GetPartyMembers()
            => _partyCore?.GetMembers() ?? new List<PartyMemberInfo>();

        public bool IsPetSummoned => _pets != null && _pets.IsPetSummoned;

        public List<PetSlotInfo> GetPets()
            => _pets?.GetPetSlots() ?? new List<PetSlotInfo>();

        public List<InventoryItemInfo> GetBagItems()
            => _inventory?.GetBagItems() ?? new List<InventoryItemInfo>();

        public List<InventoryItemInfo> GetEquippedItems()
            => _inventory?.GetEquippedItems() ?? new List<InventoryItemInfo>();
        public List<EquippedItemInfo> GetEquippedItemsDetailed()
            => _inventory?.GetEquippedItemsDetailed() ?? new List<EquippedItemInfo>();

        public List<InventoryItemInfo> GetQuestItems()
            => _inventory?.GetQuestItems() ?? new List<InventoryItemInfo>();

        public List<BuffInfo> GetBuffs()
            => _buffs?.GetActiveBuffs() ?? new List<BuffInfo>();

        public List<SkillInfo> GetSkills()
            => _skills?.GetLearnedSkills() ?? new List<SkillInfo>();

        // --- ENTIDADES AO REDOR ---
        public List<WorldEntityInfo> GetNearbyPlayers()
        {
            var list = _world?.GetNearbyPlayers() ?? new List<WorldEntityInfo>();
            uint selfId = Id;
            return selfId == 0u ? list : list.Where(p => p.ServerId != selfId).ToList();
        }

        public List<WorldEntityInfo> GetNearbyNpcs()
            => (_world?.GetMobsAndNpcs() ?? new List<WorldEntityInfo>())
                .Where(e => e.Type == 7)
                .ToList();

        public List<WorldEntityInfo> GetNearbyMobs()
            => (_world?.GetMobsAndNpcs() ?? new List<WorldEntityInfo>())
                .Where(e => e.Type == 6)
                .ToList();

        public List<DropItemInfo> GetNearbyMatts()
            => _world?.GetGroundDrops() ?? new List<DropItemInfo>();

        // --- PROPRIEDADES REATIVAS (GET LÊ MEMÓRIA / SET DISPARA AÇÃO) ---
        public uint TargetId
        {
            get => _mem.ReadUIntFromNodeAtBase(Base, "player_target_id");
            set => SelectTargetById(value);
        }
        public float TargetX
        {
            get => X;
            set => Movement.MoveTo(value, Y, Z);
        }

        public float TargetZ
        {
            get => Z;
            set => Movement.MoveTo(X, Y, value);
        }
		
		public bool DistributeStatusPoints(uint con = 0u, uint intPoints = 0u, uint str = 0u, uint dex = 0u)
        {
            return StatusPointsModule.Distribute(this, con, intPoints, str, dex);
        }
		
		public void AttackCurrentTarget()
        {
            AutoAttackModule.Execute();
        }

        public void AttackById(uint targetId)
        {
            AutoAttackModule.AttackTargetId(this, targetId);
        }

        public void MoveToAndAttackById(uint targetId, float x, float z)
        {
            AutoAttackModule.MoveAndAttack(this, targetId, x, z);
        }
		
		public void OpenDialogWithNpcId(uint npcId)
        {
            OpenNpcDialogModule.Execute(npcId);
        }

        public void OpenDialogWithNpcHex(string npcIdHex)
        {
            OpenNpcDialogModule.ExecuteHex(npcIdHex);
        }
		
		public bool IsNpcDialogOpen()
        {
            return CloseNpcDialogModule.IsDialogOpen();
        }

        public bool CloseNpcDialogWindow()
        {
            return CloseNpcDialogModule.Execute();
        }
		
		public void SelectTargetById(uint targetId)
        {
            SelectTargetModule.Execute(targetId);
        }

        public void SelectTargetByHex(string targetIdHex)
        {
            SelectTargetModule.ExecuteHex(targetIdHex);
        }
		
		public bool PickupNewQuest(uint questId)
        {
            return PickupQuestModule.TryPickupNewQuest(this, questId);
        }

        public bool FinishQuestAtNpc(uint questId, int? rewardItemIndex = null)
        {
            return FinishQuestModule.TryFinishOrContinueQuest(this, questId, rewardItemIndex);
        }
		
		public bool IsResurrectionDialogOpen()
        {
            return ResurrectionModule.IsResurrectionWindowOpen();
        }

        public ResurrectionButtonInfo GetPreferredResurrectionOption()
        {
            return ResurrectionModule.GetPreferredResurrectionButton();
        }

        public bool ReviveCharacter(ResurrectionOption? forcedOption = null)
        {
            return ResurrectionModule.Execute(forcedOption);
        }
		/// <summary>
        /// Coleta item no chão passando ServerId e tipo nativo ({IS_MAT}: 0 = drops/moedas, 1 = matts).
        /// </summary>
        public void CollectGroundItem(uint itemServerId, uint isMat)
        {
            PickupItemModule.Execute(itemServerId, isMat);
        }

        /// <summary>
        /// Coleta Matt ({IS_MAT} = 1 / 00000001).
        /// </summary>
        public void CollectMatt(uint itemServerId)
        {
            PickupItemModule.PickupMatt(itemServerId);
        }

        /// <summary>
        /// Coleta Drop ({IS_MAT} = 0 / 00000000).
        /// </summary>
        public void CollectDrop(uint itemServerId)
        {
            PickupItemModule.PickupDrop(itemServerId);
        }

        /// <summary>
        /// Coleta Moedas ({IS_MAT} = 0 / 00000000 na função nativa).
        /// </summary>
        public void CollectCoins(uint itemServerId)
        {
            PickupItemModule.PickupCoins(itemServerId);
        }
		
		/// <summary>
        /// Fabrica um item passando o ID do item e a quantidade (padrão 1).
        /// </summary>
        public bool CraftItemById(uint itemId, uint amount = 1u)
        {
            return CraftItemModule.Execute(itemId, amount);
        }
		
		public void InvitePlayerToParty(uint targetPlayerId)
        {
            InvitePartyModule.Execute(targetPlayerId);
        }

        public PendingDialogInvite GetPendingDialogInvite()
        {
            return AcceptPartyModule.ReadPendingInvite();
        }

        public void AcceptPartyInvite(uint leaderId, uint timeHit)
        {
            AcceptPartyModule.Execute(leaderId, timeHit);
        }

        public bool TryAcceptPendingPartyInvite(ICollection<uint> allowedLeaderIds = null)
        {
            return AcceptPartyModule.TryAcceptGroupInvite(allowedLeaderIds);
        }
		
		public CharacterCastMode CastMode
        {
            get => CastSkillModule.CharacterMode;
            set => CastSkillModule.CharacterMode = value;
        }

        public SkillInfo GetSkillInfo(uint skillId)
        {
            return CastSkillModule.GetSkillState(this, skillId);
        }

        public float GetSkillRange(uint skillId)
        {
            return GetSkillInfo(skillId)?.Range ?? 0f;
        }

        public bool CanUseSkill(uint skillId)
        {
            return CastSkillModule.IsSkillReady(this, skillId);
        }

        public bool UseSkillOrBuff(
            uint skillId,
            bool requireSkillInList = false,
            float? targetDistance = null,
            CharacterCastMode? modeOverride = null)
        {
            return CastSkillModule.TryCast(this, skillId, requireSkillInList, targetDistance, modeOverride);
        }
		
		public List<NpcShopBagInfo> GetNpcShopBags()
        {
            return NpcTrade.GetNpcBagsOrdered();
        }

        public NpcShopItemInfo FindNpcShopItem(uint itemId, int? slotAdjustment = null)
        {
            return NpcTrade.FindShopItem(itemId, slotAdjustment ?? -1);
        }

        public bool BuyItem(uint itemId, uint amount, int? slotAdjustment = null)
        {
            return NpcTrade.BuyItem(itemId, amount, slotAdjustment);
        }

        public bool SellItem(uint itemId, uint amount)
        {
            return NpcTrade.SellItem(itemId, amount);
        }
		
		public void MoveSimple(float x, float z)
        {
            Movement.MoveToGround(x, z);
        }

        public void MoveNavigate(float x, float z, int altitude)
        {
            Movement.NavigateTo(x, z, altitude, this);
        }

        public void ToggleFlyState()
        {
            Movement.ToggleFly();
        }
        public void MoveAutoPath(float x, float y, float z, uint npcId = 0u, uint questId = 0u)
        {
            Movement.AutoPath(x, y, z, npcId, questId);
        }
        public void MoveToFly(float rawX, float rawZ, int altitude)
        {
            Movement.MoveToFly(rawX, rawZ, altitude);
        }
		
		public void SummonMount(uint mountIndex = 0u)
        {
            MountModule.Summon(mountIndex);
        }

        public void StoreMount()
        {
            MountModule.Store();
        }
		
		public bool EquipeItem(uint bagIndex, uint equipIndex)
        {
            return Equip.EquipeItem(bagIndex, equipIndex);
        }

        public uint GetItemEssenceAddress(uint itemId)
        {
            if (_essenceLookup == null)
                _essenceLookup = new ItemEssenceLookup(_mem, _asm);

            return _essenceLookup.GetItemEssenceAddress(itemId);
        }

    }
}