using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;

namespace Full_Bot
{   ///
    ///Platicamente toda informacao do player esta aqui...
    ///No proprio player obtem informacoes do mundo e itens
    ///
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
        /// <summary>Esse literalmente o PlayerStruct/CEEHostPlayer </summary>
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
        /// <summary>nome do char </summary>
        public string Name
        {
            get
            {
                int pid = _mem.Process != null ? _mem.Process.Id : 0;
                uint pBase = Base;
                if (pBase == 0 && _mem.GetWindowTitle() != "Deslogado") _mem.SetWindowTitle("Deslogado");
                if (pBase == 0) return pid > 0 ? $"PID: {pid} (Deslogado)" : "Deslogado";

                string n = _mem.ReadUnicodeStringByNode("player_name", 32);
                if (string.IsNullOrWhiteSpace(n))
                    return pid > 0 ? $"PID: {pid}" : "Sem Nome";
                if (n != _mem.GetWindowTitle()) _mem.SetWindowTitle(n);
                return n;
            }
        }
        /// <summary>o nome do local que ele esta atualmente </summary>
        public string CurrentRegionName => _mem.ReadUnicodeStringByNode("current_location", 64);
        /// <summary>player id </summary>
        public uint Id => _mem.ReadUIntFromNodeAtBase(Base, "player_id");
        /// <summary>current hp </summary>
        public uint HP => _mem.ReadUIntFromNodeAtBase(Base, "player_hp");
        /// <summary>hp maximo </summary>
        public uint HPMax => _mem.ReadUIntFromNodeAtBase(Base, "player_hp_max");
        /// <summary>current mp </summary>
        public uint MP => _mem.ReadUIntFromNodeAtBase(Base, "player_mp");
        /// <summary>mp maximo </summary>
        public uint MPMax => _mem.ReadUIntFromNodeAtBase(Base, "player_mp_max");
        /// <summary>retorna class do char </summary>
        public uint CharClass => _mem.ReadUIntFromNodeAtBase(Base, "player_class");
        /// <summary>retorna nome da classe do char </summary>
        public string CharClassName
        {
            get
            {
                switch (this.CharClass)
                {
                    case 0: return "Guerreiro";
                    case 1: return "Mago";
                    case 2: return "Espiritualista";
                    case 3: return "Feiticeira";
                    case 4: return "Bárbaro";
                    case 5: return "Mercenário";
                    case 6: return "Arqueiro";
                    case 7: return "Sacerdote";
                    case 8: return "Arcano";
                    case 9: return "Místico";
                    case 10: return "Retalhador";
                    case 11: return "Tormentador";
                    default: return "Desconhecido";
                }
            }
        }

        /// <summary>
        /// Retorna o servico de skill do char atual
        /// </summary>
        public uint CharSkillService
        {
            get
            {
                switch (this.CharClass)
                {
                    case 0: return CharClassService.WR;
                    case 1: return CharClassService.MG;
                    case 2: return CharClassService.ESP;
                    case 3: return CharClassService.WF;
                    case 4: return CharClassService.WB;
                    case 5: return CharClassService.MC;
                    case 6: return CharClassService.EA;
                    case 7: return CharClassService.EP;
                    case 8: return CharClassService.SK;
                    case 9: return CharClassService.MS;
                    case 10: return CharClassService.RT;
                    case 11: return CharClassService.TM;
                    default: return 0;
                }
            }
        }
        /// <summary>level </summary>
        public uint Level => _mem.ReadUIntFromNodeAtBase(Base, "player_level");
        /// <summary>alma </summary>
        public uint Alma => _mem.ReadUIntFromNodeAtBase(Base, "player_alma");
        /// <summary>dinheiro </summary>
        public uint Money => _mem.ReadUIntFromNodeAtBase(Base, "player_money");
        /// <summary>fama </summary>
        public uint Fama => _mem.ReadUIntFromNodeAtBase(Base, "player_fama");
        /// <summary>retorna o cultivo atual </summary>
        public uint Cultivo => _mem.ReadUIntFromNodeAtBase(Base, "player_cultivo");
        /// <summary>retorna o nome do cultivo atual </summary>
        public string CultivoName
        {
            get
            {
                switch ((int)this.Cultivo)
                {
                    case 0: return "Leal";
                    case 1: return "Astuto";
                    case 2: return "Harmonioso";
                    case 3: return "Lúcido";
                    case 4: return "Enigmático";
                    case 5: return "Ameaçador";
                    case 6: return "Sinistro";
                    case 7: return "Nirvana";
                    case 8: return "Mahayana";
                    case 20: return "Nobre";
                    case 21: return "Iluminado";
                    case 22: return "Imortal";
                    case 30: return "Diabólico";
                    case 31: return "Infernal";
                    case 32: return "Demoníaco";
                    default: return "Unknown";
                }
            }
        }
        public uint XP => _mem.ReadUIntFromNodeAtBase(Base, "player_xp_current");
        /// <summary>ataque fisico minimo </summary>
        public uint AtkFmin => _mem.ReadUIntFromNodeAtBase(Base, "player_atk_Fmin");
        /// <summary>ataque fisico maximo </summary>
        public uint AtkFmax => _mem.ReadUIntFromNodeAtBase(Base, "player_atk_Fmax");
        /// <summary>ataque magico minimo </summary>
        public uint AtkMmin => _mem.ReadUIntFromNodeAtBase(Base, "player_atk_Mmin");
        /// <summary>ataque magico maximo </summary>
        public uint AtkMmax => _mem.ReadUIntFromNodeAtBase(Base, "player_atk_Mmax");
        /// <summary>defesa de metal </summary>
        public uint DefMetal => _mem.ReadUIntFromNodeAtBase(Base, "player_mag_def_metal");
        /// <summary>defesa de madeira </summary>
        public uint DefWood => _mem.ReadUIntFromNodeAtBase(Base, "player_mag_def_wood");
        /// <summary>defesa de agua </summary>
        public uint DefWather => _mem.ReadUIntFromNodeAtBase(Base, "player_mag_def_wather");
        /// <summary>defesa de fogo </summary>
        public uint DefFire => _mem.ReadUIntFromNodeAtBase(Base, "player_mag_def_fire");
        /// <summary>defesa de terra </summary>
        public uint DefGround => _mem.ReadUIntFromNodeAtBase(Base, "player_mag_def_ground");
        /// <summary>defesa fisica </summary>
        public uint DefFisica => _mem.ReadUIntFromNodeAtBase(Base, "player_phys_def");
        /// <summary>status de acao 1:parado, qualquer outro acao/coleta </summary>
        public ushort Idle => _mem.ReadUShortFromNodeAtBase(Base, "player_idle");
        /// <summary>retorna quantos movimentos fisicos jogador fez apos o login </summary>
        public ushort ActionsCount => _mem.ReadUShortFromNodeAtBase(Base, "player_actions_count");
        /// <summary>retorna o tempo atual da secao do player no jogo </summary>
        public uint LoggedTime => _mem.ReadUIntFromNodeAtBase(Base, "player_logged_time");
        /// <summary>retorna tipo de movimento 0:ape,1:nadando,2:voando </summary>
        public uint MoveMode => _mem.ReadUIntFromNodeAtBase(Base, "player_move_mode");
        /// <summary>velocidade ape </summary>
        public float SpeedWalk => _mem.ReadFloatFromNodeAtBase(Base, "player_speed_walk");
        /// <summary>velocidade de nado </summary>
        public float SpeedSwim => _mem.ReadFloatFromNodeAtBase(Base, "player_speed_swim");
        /// <summary>velocidade de voo </summary>
        public float SpeedFly => _mem.ReadFloatFromNodeAtBase(Base, "player_speed_fly");
        /// <summary>pontos de status disponiveis para distribuir </summary>
        public uint AvailablePoints => _mem.ReadUIntFromNodeAtBase(Base, "player_points_disponible");
        /// <summary>retorna se player esta preso com janela de npc aberta </summary>
        public uint NpcDialogIsOpen => _mem.ReadUIntFromNodeAtBase(Base, "player_dialog_open");
        /// <summary>pontos atuais de concentracao </summary>
        public uint PointsCon => _mem.ReadUIntFromNodeAtBase(Base, "player_points_con");
        /// <summary>pontos atuais de inteligencia </summary>
        public uint PointsInt => _mem.ReadUIntFromNodeAtBase(Base, "player_points_int");
        /// <summary>pontos autais de forca </summary>
        public uint PointsFor => _mem.ReadUIntFromNodeAtBase(Base, "player_points_for");
        /// <summary>pontos atuais de destreza </summary>
        public uint PointsDes => _mem.ReadUIntFromNodeAtBase(Base, "player_points_des");
        /// <summary>retorna o tempo restante para usar novamente o item de ressureicao, se == 0 pode usar </summary>
        public uint ResurrectionScrollState => _mem.ReadUIntFromNodeAtBase(Base, "player_can_use_pergresurrection");

        // --- COORDENADAS NATIVAS BRUTAS ---
        public float X => _mem.ReadFloatFromNodeAtBase(Base, "player_pos_x");
        public float Y => _mem.ReadFloatFromNodeAtBase(Base, "player_pos_y");
        public float Z => _mem.ReadFloatFromNodeAtBase(Base, "player_pos_z");

        //somente para form ou visualizacao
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

        /// <summary>
        /// obtem o mob/npc/player/pet selecionado retorna server id
        /// seleciona alvo somente server id
        /// </summary>
        public uint TargetId
        {
            get => _mem.ReadUIntFromNodeAtBase(Base, "player_target_id");
            set => SelectTargetById(value);
        }
        //ignore
        public float TargetX
        {
            get => X;
            set => Movement.MoveTo(value, Y, Z);
        }
        //ignore
        public float TargetZ
        {
            get => Z;
            set => Movement.MoveTo(X, Y, value);
        }
        /// <summary>
        /// Distribui pontos de status disponiveis
        /// </summary>
        /// <param name="con">int</param>
        /// <param name="intPoints">int</param>
        /// <param name="str">int</param>
        /// <param name="dex">int</param>
        /// <returns></returns>
        public bool DistributeStatusPoints(uint con = 0u, uint intPoints = 0u, uint str = 0u, uint dex = 0u)
        {
            return StatusPointsModule.Distribute(this, con, intPoints, str, dex);
        }
        /// <summary>
        /// ataca alvo atual ja no target ele vai sozinho ate o alvo
        /// </summary>
        public void AttackCurrentTarget()
        {
            AutoAttackModule.Execute();
        }
        /// <summary>
        /// seta um server id para atacar ele vai sozinho ate o alvo
        /// </summary>
        /// <param name="targetId"></param>
        public void AttackById(uint targetId)
        {
            AutoAttackModule.AttackTargetId(this, targetId);
        }
        /// <summary>
        /// move se para a posicao do mob e ataca automaticamente
        /// </summary>
        /// <param name="targetId"> mob server id</param>
        /// <param name="x"></param>
        /// <param name="z"></param>
        public void MoveToAndAttackById(uint targetId, float x, float z)
        {
            AutoAttackModule.MoveAndAttack(this, targetId, x, z);
        }
        /// <summary>
        /// abre dialogo simples com npc
        /// </summary>
        /// <param name="npcId">npc server id em decimal</param>
        public void OpenDialogWithNpcId(uint npcId)
        {
            OpenNpcDialogModule.Execute(npcId);
        }
        /// <summary>
        /// abre dialogo simples com npc
        /// </summary>
        /// <param name="npcIdHex">npc server id em hex</param>
        public void OpenDialogWithNpcHex(string npcIdHex)
        {
            OpenNpcDialogModule.ExecuteHex(npcIdHex);
        }
        /// <summary>
        /// checa se janela do npc esta aberta
        /// </summary>
        /// <returns></returns>
        public bool IsNpcDialogOpen()
        {
            return CloseNpcDialogModule.IsDialogOpen();
        }
        /// <summary>
        /// fecha qualquer janela aberta com npc
        /// </summary>
        /// <returns></returns>
        public bool CloseNpcDialogWindow()
        {
            return CloseNpcDialogModule.Execute();
        }
        /// <summary>
        /// seleciona alvo por id em decimal
        /// </summary>
        /// <param name="targetId"></param>
        public void SelectTargetById(uint targetId)
        {
            SelectTargetModule.Execute(targetId);
        }
        /// <summary>
        /// seleciona alvo por id em hex
        /// </summary>
        /// <param name="targetIdHex"></param>
        public void SelectTargetByHex(string targetIdHex)
        {
            SelectTargetModule.ExecuteHex(targetIdHex);
        }
        /// <summary>
        /// pega quest nova, requer estar com dialo simples com npc
        /// </summary>
        /// <param name="questId">quest id</param>
        /// <returns></returns>
        public bool PickupNewQuest(uint questId)
        {
            return PickupQuestModule.TryPickupNewQuest(this, questId);
        }
        /// <summary>
        /// finalisa quest escolhendo o item pelo index
        /// </summary>
        /// <param name="questId">quest id</param>
        /// <param name="rewardItemIndex">recompensa index</param>
        /// <returns></returns>
        public bool FinishQuestAtNpc(uint questId, int? rewardItemIndex = null)
        {
            return FinishQuestModule.TryFinishOrContinueQuest(this, questId, rewardItemIndex);
        }
        /// <summary>
        /// Retona boleano se quest ja foi feita
        /// </summary>
        /// <param name="questId">ID da quest para consulta</param>
        /// <returns></returns>
        public bool QuestFinished(uint questId)
        {
            return _activeQuests.GetFinishedQuests(questId);
        }
        /// <summary>
        /// checa se a janela de morte esta aberta
        /// </summary>
        /// <returns></returns>
        public bool IsResurrectionDialogOpen()
        {
            return ResurrectionModule.IsResurrectionWindowOpen();
        }
        /// <summary>
        /// obtem as preferencias de ressureicao
        /// </summary>
        /// <returns></returns>
        public ResurrectionButtonInfo GetPreferredResurrectionOption()
        {
            return ResurrectionModule.GetPreferredResurrectionButton();
        }
        /// <summary>
        /// revive em cidade, por item no local da morte, por ep no local da morte
        /// </summary>
        /// <param name="forcedOption">define a opcao de reviver, mesmo que ja tenha padrao pode se forcar reviver desde que disponivel de outra forma</param>
        /// <returns></returns>
        public bool ReviveCharacter(ResurrectionOption? forcedOption = null)
        {
            return ResurrectionModule.Execute(forcedOption);
        }
        /// <summary>
        /// Coleta item no chão passando ServerId e tipo nativo ({IS_MAT}: 0 = drops/moedas, 1 = matts).
        /// </summary>
        /// <param name="itemServerId">item server id</param>
        /// <param name="isMat">tipo de item para coletar</param>
        public void CollectGroundItem(uint itemServerId, uint isMat)
        {
            PickupItemModule.Execute(itemServerId, isMat);
        }

        /// <summary>
        /// Coleta Matt ({IS_MAT} = 1 / 00000001).
        /// requer esperar a acao terminar, pois o item e cavado
        /// </summary>
        /// <param name="itemServerId">item server id</param>
        public void CollectMatt(uint itemServerId)
        {
            PickupItemModule.PickupMatt(itemServerId);
        }

        /// <summary>
        /// Coleta Drop ({IS_MAT} = 0 / 00000000).
        /// </summary>
        /// <param name="itemServerId">item server id</param>
        public void CollectDrop(uint itemServerId)
        {
            PickupItemModule.PickupDrop(itemServerId);
        }

        /// <summary>
        /// Coleta Moedas ({IS_MAT} = 0 / 00000000 na função nativa).
        /// </summary>
        /// <param name="itemServerId">item server id</param>
        public void CollectCoins(uint itemServerId)
        {
            PickupItemModule.PickupCoins(itemServerId);
        }

        /// <summary>
        /// Fabrica um item passando o ID do item e a quantidade (padrão 1).
        /// Requer ter dialogo simples aberto com npc
        /// </summary>
        /// <param name="itemId">item id</param>
        /// <param name="amount">quantidade</param>
        public bool CraftItemById(uint itemId, uint amount = 1u)
        {
            return CraftItemModule.Execute(itemId, amount);
        }
        /// <summary>
        /// chama alguem para seu grupo, requer que vc nao esteja ja em grupo ou voce seja lider do grupo atual
        /// </summary>
        /// <param name="targetPlayerId">alvo para chamar char_id</param>
        public void InvitePlayerToParty(uint targetPlayerId)
        {
            InvitePartyModule.Execute(targetPlayerId);
        }
        /// <summary>
        /// obtem o ultimo pedido de se juntar ao grupo
        /// </summary>
        /// <returns></returns>
        public PendingDialogInvite GetPendingDialogInvite()
        {
            return AcceptPartyModule.ReadPendingInvite();
        }
        /// <summary>
        /// aceita grupo 
        /// o time hit vem de GetPendingDialogInvite()
        /// </summary>
        /// <param name="leaderId">id de quem mandou</param>
        /// <param name="timeHit">o timer do recebimento</param>
        public void AcceptPartyInvite(uint leaderId, uint timeHit)
        {
            AcceptPartyModule.Execute(leaderId, timeHit);
        }
        /// <summary>
        /// Aceita grupo somente de ids na lista
        /// </summary>
        /// <param name="allowedLeaderIds">ids permitidos</param>
        /// <returns></returns>
        public bool TryAcceptPendingPartyInvite(ICollection<uint> allowedLeaderIds = null)
        {
            return AcceptPartyModule.TryAcceptGroupInvite(allowedLeaderIds);
        }
        /// <summary>
        /// definicao do player 0 = usa tudo auto atakfisico e magia, 1 = somente magia
        /// </summary>
        public CharacterCastMode CastMode
        {
            get => CastSkillModule.CharacterMode;
            set => CastSkillModule.CharacterMode = value;
        }
        /// <summary>
        /// obtem todas informacoes da abilidade aprendida
        /// </summary>
        /// <param name="skillId">skill id</param>
        /// <returns></returns>
        public SkillInfo GetSkillInfo(uint skillId)
        {
            return CastSkillModule.GetSkillState(this, skillId);
        }
        /// <summary>
        /// obtem a distancia minima para usar a skill e buff
        /// Se retorno for menor que 1 e corpo a corpo, deve mover personagem para ficar no minimo 3 metros de distancia do mob/alvo
        /// </summary>
        /// <param name="skillId">id skill ou buff</param>
        /// <returns></returns>
        public float GetSkillRange(uint skillId)
        {
            return GetSkillInfo(skillId)?.Range ?? 0f;
        }
        /// <summary>
        /// verifica se skill ou buff esta read pronta para ser usada
        /// </summary>
        /// <param name="skillId">id skill ou buff</param>
        /// <returns></returns>
        public bool CanUseSkill(uint skillId)
        {
            return CastSkillModule.IsSkillReady(this, skillId);
        }
        /// <summary>
        /// CastSkill by Function Game 2.0
        /// </summary>
        /// <param name="skillId"></param>
        /// <returns></returns>
        public bool UseSkillOrBuff(uint skillId)
        {
            return CastSkillModule.CastSkillF(skillId);
        }
        /// <summary>
        /// usa skill que esteja na lista de aprendidas by sendpack
        /// </summary>
        /// <param name="skillId">skill id ou buff id</param>
        /// <param name="requireSkillInList">verificar skill antes</param>
        /// <param name="targetDistance">distancia do alvo</param>
        /// <param name="modeOverride">restricao para char que so usam magia, 0 = qualquer, 1 = magicos so magia</param>
        /// <returns></returns>
        public bool UseSkillOrBuff(
            uint skillId,
            bool requireSkillInList = false,
            float? targetDistance = null,
            CharacterCastMode? modeOverride = null)
        {
            return CastSkillModule.TryCast(this, skillId, requireSkillInList, targetDistance, modeOverride);
        }
        /// <summary>
        /// retorna o total de bags do npc e seus index, requer abrir dialago de compra com ele
        /// </summary>
        /// <returns></returns>
        public List<NpcShopBagInfo> GetNpcShopBags()
        {
            return NpcTrade.GetNpcBagsOrdered();
        }
        /// <summary>
        /// procura item especifico pelo id na bag do npc, requer abrir dialago de compra com ele
        /// </summary>
        /// <param name="itemId">item id</param>
        /// <param name="slotAdjustment">alguns clientes tem deslocamente nos index, a maioria nao default e 0</param>
        /// <returns></returns>
        public NpcShopItemInfo FindNpcShopItem(uint itemId, int? slotAdjustment = null)
        {
            return NpcTrade.FindShopItem(itemId, slotAdjustment ?? -1);
        }
        /// <summary>
        /// Compra item do npc diretamente sem checagem, porem nao requer abrir dialogo se saber o index do slot
        /// </summary>
        /// <param name="itemId">item id</param>
        /// <param name="amount">quantidade</param>
        /// <param name="slotindex">posicao do item nas bags do npc</param>
        /// <returns></returns>
        public bool BuyItem(uint itemId, uint amount, uint slotindex)
        {
            return NpcTrade.BuyItem(itemId, amount, slotindex);
        }
        /// <summary>
        /// compra itens do npc procura o item sozinho mais requer que tenha aberto dialogo de compra com npc
        /// evitar usar este.
        /// </summary>
        /// <param name="itemId">item id</param>
        /// <param name="amount">quantidade</param>
        /// <returns></returns>
        public bool BuyItem(uint itemId, uint amount)
        {
            return NpcTrade.BuyItem(itemId, amount);
        }
        /// <summary>
        /// vende itens da bag/inventario do player ja cumprindo os riquisitos
        /// </summary>
        /// <param name="itemId">id do item</param>
        /// <param name="amount">quantidade, obs equipamentos amount sempre 1</param>
        /// <returns></returns>
        public bool SellItem(uint itemId, uint amount)
        {
            return NpcTrade.SellItem(itemId, amount);
        }


        /// <summary>
        /// Usado em MoveNavigate/MoveAutoPath para alterar altitude apos setado ele escala sozinho nao ha necessidade de chamar novamente apos uso.
        /// </summary>
        /// <param name="altitude">altera altitude durante voo mim 0-69 max</param>
        public void SetAltFly(int altitude)
        {
            Movement.SetFlyAltitude(altitude);
        }
        /// <summary>
        /// Usado mais para se aprocimar de mobs para atacar ou usar skills
        /// </summary>
        /// <param name="x"></param>
        /// <param name="z"></param>
        public void MoveSimple(float x, float z)
        {
            Movement.MoveToGround(x, z);
        }
        /// <summary>
        /// Mesma coisa do MoveToFly com diferenca que faz todas checagens antes para evitar erros mais confiavel!
        /// </summary>
        /// <param name="x">float</param>
        /// <param name="z">float</param>
        /// <param name="altitude">int 0-69</param>
        public void MoveNavigate(float x, float z, int altitude)
        {
            Movement.NavigateTo(x, z, altitude, this);
        }
        /// <summary>
        /// Altera o status voando automaticamente, se estiver voando para, se estiver no solo voa
        /// </summary>
        public void ToggleFlyState()
        {
            Movement.ToggleFly();
        }
        /// <summary>
        /// Move se para distino usando o auto trajeto do sistema
        /// Desvia automaticamente de obstaculos
        /// Vai a pe ou voando automaticamente calculando distancia
        /// Se npc id for passado ele abre dialago automaticamente
        /// Se quest id for passado checa se npc id tambem foi, requisitos ok abre dialogo direto na quest de destino
        /// ideal para cidades e aredores de cidades, ainda assim pode acontecer de parar sozinho por passar perto de mais de obstaculos
        /// pode ser utilazo dentro de DGs para nao ficar preso nos labirintos, curvas e obstaculos
        /// </summary>
        /// <param name="x">float</param>
        /// <param name="y">float</param>
        /// <param name="z">float</param>
        /// <param name="npcId">Auto path nao aceita server_id aqui se passa e o id do npc que consta no database elemment.data npcs.data</param>
        /// <param name="questId">O id da quest alvo</param>
        public void MoveAutoPath(float x, float y, float z, uint npcId = 0u, uint questId = 0u)
        {
            Movement.AutoPath(x, y, z, npcId, questId);
        }
        /// <summary>
        /// Manda ir para destino voando e aplica altitude
        /// </summary>
        /// <param name="rawX">float</param>
        /// <param name="rawZ">float</param>
        /// <param name="altitude">int 0-69</param>
        public void MoveToFly(float rawX, float rawZ, int altitude)
        {
            Movement.MoveToFly(rawX, rawZ, altitude);
        }
        /// <summary>
        /// Invoca pet ou montaria
        /// </summary>
        /// <param name="mountIndex">a posicao do pet/montaria no cural/gaiola</param>
		public void SummonMount(uint mountIndex = 0u)
        {
            MountModule.Summon(mountIndex);
        }
        /// <summary>
        /// Guarda qualquer pet/montaria invocada
        /// </summary>
        public void StoreMount()
        {
            MountModule.Store();
        }
        /// <summary>
        /// equipa um item no player/char
        /// </summary>
        /// <param name="bagIndex">0-31 ~ 32 slots</param>
        /// <param name="equipIndex">ex EquippedSlotType.Weapon .Cap .Colar .Manto .Armor .Cinto .Perneira .Botas .Mangas .Ring1 .Ring2 .Munition .Flyer .Amuleto .Hierograma</param>
        /// <returns></returns>
        public bool EquipeItem(uint bagIndex, uint equipIndex)
        {
            return Equip.EquipeItem(bagIndex, equipIndex);
        }
        /// <summary>
        /// Retorna [0] = uint_essence_address e [1] = int_data_type (cast para (int)res[1])
        /// </summary>
        /// <param name="itemId">e o id de qualquer coisa que coste no element.data</param>
        public uint[] GetItemEssenceData(uint itemId)
        {
            return EssenceLookup.GetItemEssenceData(itemId);
        }
        /// <summary>
        /// Retorna o endereco com todos os dados padroes do item/servico/mobs/npcs
        /// </summary>
        /// <param name="itemId">e o id de qualquer coisa que coste no element.data</param>
        public uint GetItemEssenceAddress(uint itemId)
        {
            return EssenceLookup.GetItemEssenceAddress(itemId);
        }
        /// <summary>
        /// Retorna boleano comparacao de dois itens baseado em dois itens
        /// </summary>
        /// <param name="bot_item_essence">O item do char ou qualquer outro que queira trocar por melhor</param>
        /// <param name="target_item_essence">O item alvo para ver se e superior melhor</param>
        /// <param name="data_type">ex NpcItemType.Weapon .Armor .Jewelry .Munition</param>
        /// <param name="char_type">ex CharBuildType.Heavy .Light .Magic</param>
        public bool CompareItems(uint bot_item_essence, uint target_item_essence, int data_type, int char_type)
        {
            return Comparator.CompareItems(bot_item_essence, target_item_essence, data_type, char_type);
        }
        /// <summary>
        /// Retorna boleano checagem se o servico do npc e o que queremos
        /// </summary>
        /// <param name="service_id">O id do servico do npc</param>
        /// <param name="item_type">ex NpcItemType.Weapon .Armor .Jewelry .Munition, ou custom</param>
        /// <returns></returns>
        public bool NpcGetServiceType(uint service_id, int item_type)
        {
            return NpcServiceModule.NpcGetServiceType(service_id, item_type);
        }
        /// <summary>
        /// obten a lista de itens/skills e outros do npc sem necessecidade de abrir dialogo, recomendado!
        /// </summary>
        /// <param name="service_id">service id</param>
        /// <returns></returns>
        public NpcSellSlotEntry[] NpcGetSellServiceItems(uint service_id)
        {
            return NpcServiceModule.NpcGetSellServiceItems(service_id);
        }
        /// <summary>
        /// segue summary xml igual a BuyAndEquipUpgrade
        /// </summary>
        /// <param name="equiped_index"></param>
        /// <param name="item_type"></param>
        /// <param name="item_major"></param>
        /// <param name="char_type"></param>
        /// <param name="slots_range"></param>
        /// <returns></returns>
        public NpcUpgradeCandidate FindBestNpcUpgradeCandidate(int equiped_index, int item_type, uint item_major, int char_type, int[] slots_range = null)
        {
            return NpcUpgradeModule.FindBestNpcUpgradeCandidate(
                equiped_index, item_type, item_major, char_type, slots_range);
        }
        /// <summary>
        /// compra intem e ja equipa o mesmo
        /// </summary>
        /// <param name="equiped_index">
        /// o index do item do char que quer melhorar
        /// Ex: EquippedSlotType.Weapon .Cap .Colar .Manto .Armor .Cinto .Perneira .Botas .Mangas .Ring1 .Ring2 .Munition .Flyer .Amuleto .Hierograma
        /// </param>
        /// <param name="item_type">
        /// o item para procurar
        /// Ex: NpcItemType.Weapon .Armor .Jewelry .Munition
        /// </param>
        /// <param name="item_major"></param>
        /// o subtipo de item a procurar
        /// NpcItemMajor.Any .ArmorBody .Leggings .Boots .Helmet .Bracers .Cape .DualSwords .Polearm .AxeHammer .Bow .FistClaw .MagicWeapon .Necklace .BeltOrnament .Ring .Arrow .Bolt .Bullet
        /// <param name="char_type"></param>
        /// o tipo de char pesado, leve, magico
        /// Ex: CharBuildType.Heavy .Light .Magic
        /// <param name="slots_range"></param>
        /// null sem filtro de slots para procurar em todas as bags, ou com filtro muito mais rapido
        /// Ex: NpcShopSlots.Weapon_DualSwords .Weapon_DualBlades .Weapon_SingleBlade .Weapon_SingleSword .Weapon_JustaLance .Weapon_Lance .Weapon_Stake .Weapon_LongAxe .Weapon_Sledgehammer .Weapon_DualAxes .Weapon_DualHammers .Weapon_IronFist .Weapon_Claw .Weapon_Bow .Weapon_Crossbow .Weapon_Sling .Weapon_Scepter .Weapon_MagicSword .Weapon_Staff .Weapon_Wheel .Munition_Arrow .Munition_Bolt .Munition_Bullet .Armor_Heavy .Armor_Light .Armor_Magic .Cape_Default .Cap_HeavyOrLight .Cap_Magic .NeckBelt_PhysDef .NeckBelt_Evasion .NeckBelt_MagDef .Ring_PhysAtk .Ring_MagAtk
        /// <param name="closeDialogAfter">Fecha janela dialogo com npc a terminar</param>
        /// <returns></returns>
        public bool BuyAndEquipUpgrade(int equiped_index, int item_type, uint item_major, int char_type, int[] slots_range = null, bool closeDialogAfter = false)
        {
            return BuyAndEquipHandler.BuyAndEquipUpgrade(equiped_index, item_type, item_major, char_type, slots_range, closeDialogAfter);
        }
        /// <summary>
        /// Consulta o item pelo ID na Essence, identifica sua categoria (NpcItemType),
        /// subtipo (NpcItemMajor) e build recomendada (CharBuildType).
        /// Retorna todos os campos zerados caso não se enquadre nos critérios.
        /// </summary>
        /// <param name="itemId">Id do item</param>
        /// <summary>
        /// Consulta o item pelo ID na Essence, identifica sua categoria (NpcItemType),
        /// subtipo (NpcItemMajor) e build recomendada (CharBuildType) usando os códigos
        /// determinísticos da Essence. Retorna todos os campos zerados caso inválido.
        /// </summary>
        public ItemSpecInfo GetItemSpecInfo(uint itemId)
        {
            return SpecAnalyzer.AnalyzeItem(itemId);
        }
        /// <summary>
        /// Repara todos os itens equipados
        /// $param npc.serverid
        /// </summary>
        public void RepairAll(uint? npcServerId = null, bool closeDialogAfter = false, int waitAfterMs = 1000)
        {
            RepairAllModule.ExecuteWithNpc(this, npcServerId, closeDialogAfter, waitAfterMs);
        }
        /// <summary>
        /// Compra skill/buff sem nenhuma checagem diretamente
        /// </summary>
        public bool BuySkill(uint skillId)
        {
            return BuySkillModule.Execute(skillId);
        }
        /// <summary>
        /// Consulta se uma skill específica pertence ao serviço/essence informado, avalia todos os requisitos
        /// (classe, nível, cultivo, nível máximo, alma e moedas) e retorna o status completo de preferência.
        /// <param name="essenceId">
        /// ID do serviço de treino. Passe <see cref="CharSkillService"/> para usar automaticamente o serviço da classe do personagem atual, 
        /// ou defina manualmente via <see cref="CharClassService"/> (.WR, .MG, .WB, .WF, .EA, .EP, .MC, .ESP, .SK, .MS, .RT, .TM).
        /// </param>
        /// </summary>
        public SkillUpgradeService.SkillPreferenceStatus GetSkillPreference(uint essenceId, uint skillId)
            => SkillUpgradeModule.GetSkillPreference(essenceId, skillId);
        /// <summary>
        /// Verifica se uma skill preferencial está disponível no serviço, atende a todos os requisitos
        /// do personagem e possui alma e moedas suficientes para compra imediata.
        /// <param name="essenceId">
        /// ID do serviço de treino. Passe <see cref="CharSkillService"/> para usar automaticamente o serviço da classe do personagem atual, 
        /// ou defina manualmente via <see cref="CharClassService"/> (.WR, .MG, .WB, .WF, .EA, .EP, .MC, .ESP, .SK, .MS, .RT, .TM).
        /// </param>
        /// </summary>
        public bool CanBuyPreferredSkill(uint essenceId, uint skillId)
            => SkillUpgradeModule.CanBuyPreferredSkill(essenceId, skillId);
        /// <summary>
        /// Retorna todas as skills do serviço que podem ser aprendidas ou evoluídas de acordo com o
        /// estado atual do personagem e os requisitos da ElementSkill.dll.
        /// <param name="serviceId">
        /// ID do serviço de treino. Passe <see cref="CharSkillService"/> para usar automaticamente o serviço da classe do personagem atual, 
        /// ou defina manualmente via <see cref="CharClassService"/> (.WR, .MG, .WB, .WF, .EA, .EP, .MC, .ESP, .SK, .MS, .RT, .TM).
        /// </param>
        /// </summary>
        public List<SkillUpgradeInfo> GetAvailableSkills(uint serviceId)
            => SkillUpgradeModule.GetAvailableSkills(serviceId);
        /// <summary>
        /// Retorna apenas as skills já aprendidas do serviço que possuem próximo nível disponível para evolução.
        /// <param name="serviceId">
        /// ID do serviço de treino. Passe <see cref="CharSkillService"/> para usar automaticamente o serviço da classe do personagem atual, 
        /// ou defina manualmente via <see cref="CharClassService"/> (.WR, .MG, .WB, .WF, .EA, .EP, .MC, .ESP, .SK, .MS, .RT, .TM).
        /// </param>
        /// </summary>
        public List<SkillUpgradeInfo> GetUpgradeOnlySkills(uint serviceId)
            => SkillUpgradeModule.GetUpgradeOnlySkills(serviceId);
        /// <summary>
        /// Retorna apenas as skills ainda não aprendidas do serviço que estão aptas para serem liberadas.
        /// <param name="serviceId">
        /// ID do serviço de treino. Passe <see cref="CharSkillService"/> para usar automaticamente o serviço da classe do personagem atual, 
        /// ou defina manualmente via <see cref="CharClassService"/> (.WR, .MG, .WB, .WF, .EA, .EP, .MC, .ESP, .SK, .MS, .RT, .TM).
        /// </param>
        /// </summary>
        public List<SkillUpgradeInfo> GetNewOnlySkills(uint serviceId)
            => SkillUpgradeModule.GetNewOnlySkills(serviceId);
        /// <summary>
        /// Valida os requisitos e recursos (alma e moedas) de uma skill específica e executa a compra
        /// caso esteja liberada, aplicando o delay configurado após a ação.
        /// </summary>
        public bool BuySkillIfAffordable(uint skillId, int delayAfterBuyMs = 300)
            => SkillUpgradeModule.BuySkillIfAffordable(skillId, delayAfterBuyMs);
        /// <summary>
        /// Percorre as skills elegíveis do serviço conforme o filtro selecionado (todas, evolução ou novas),
        /// valida alma e moedas e executa as compras em sequência respeitando o intervalo configurado.
        /// </summary>
        /// <param name="serviceId">
        /// ID do serviço de treino. Passe <see cref="CharSkillService"/> para usar automaticamente o serviço da classe do personagem atual, 
        /// ou defina manualmente via <see cref="CharClassService"/> (.WR, .MG, .WB, .WF, .EA, .EP, .MC, .ESP, .SK, .MS, .RT, .TM).
        /// </param>
        public int BuySkills(uint serviceId, SkillBuyFilter filter = SkillBuyFilter.AllAvailable, int delayAfterBuyMs = 300)
            => SkillUpgradeModule.BuySkills(serviceId, filter, delayAfterBuyMs);
    }
}