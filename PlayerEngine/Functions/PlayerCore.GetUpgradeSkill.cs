using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Full_Bot
{
    public sealed class SkillUpgradeInfo
    {
        public uint SkillId { get; set; }
        public uint CurrentLevel { get; set; }
        public uint NextLevel { get; set; }
        public uint MaxLevel { get; set; }
        public uint RequiredClass { get; set; }
        public bool IsAvailable { get; set; }
        public bool IsNewSkill => CurrentLevel == 0u;
        public bool IsUpgradeSkill => CurrentLevel > 0u;
        public string ActionType => IsNewSkill ? "APRENDER" : "EVOLUIR";

        public uint RequiredLevel { get; set; }
        public uint RequiredAlma { get; set; }
        public uint RequiredMoney { get; set; }
        public uint RequiredBook { get; set; }
        public uint RequiredCultivo { get; set; }
        public uint RequiredRealmLevel { get; set; }
    }

    public enum SkillBuyFilter
    {
        AllAvailable = 0,
        OnlyUpdates = 1,
        OnlyNew = 2
    }

    public sealed class SkillUpgradeService
    {
        private const string ScriptsFolder = "Scripts";
        private const string ScriptFileName = "GetSkillInfo.asm";
        private const int ResultOffset = 512;
        private const int ResultCount = 8;

        private readonly PlayerCore _player;
        private readonly MemoryProcess _mem;
        private readonly AsmRunner _asm;

        private uint _cachedSkillDllBase;
        private uint _fnCreateSkill;
        private uint _fnReqLvl;
        private uint _fnReqSp;
        private uint _fnReqMoney;
        private uint _fnReqBook;
        private uint _fnReqRealm;

        public SkillUpgradeService(PlayerCore player, MemoryProcess mem, AsmRunner asm)
        {
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _mem = mem ?? throw new ArgumentNullException(nameof(mem));
            _asm = asm ?? throw new ArgumentNullException(nameof(asm));
        }

        private static string ResolveScriptPath()
        {
            string baseDirPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ScriptsFolder, ScriptFileName);
            if (File.Exists(baseDirPath))
                return baseDirPath;

            return Path.Combine(ScriptsFolder, ScriptFileName);
        }

        private uint GetRemoteExportExact(uint dllBase, string exactName)
        {
            if (!MemoryProcess.IsValidPointer(dllBase) || string.IsNullOrEmpty(exactName))
                return 0u;

            uint eLfanew = _mem.ReadUInt(unchecked(dllBase + 0x3Cu));
            if (eLfanew == 0u || eLfanew > 0x1000u)
                return 0u;

            uint peHeader = unchecked(dllBase + eLfanew);
            uint exportRva = _mem.ReadUInt(unchecked(peHeader + 0x78u));
            if (exportRva == 0u)
                return 0u;

            uint exportDir = unchecked(dllBase + exportRva);
            uint numNames = _mem.ReadUInt(unchecked(exportDir + 0x18u));
            uint addrFuncs = unchecked(dllBase + _mem.ReadUInt(unchecked(exportDir + 0x1Cu)));
            uint addrNames = unchecked(dllBase + _mem.ReadUInt(unchecked(exportDir + 0x20u)));
            uint addrOrds = unchecked(dllBase + _mem.ReadUInt(unchecked(exportDir + 0x24u)));

            if (numNames == 0u || numNames > 10000u)
                return 0u;

            for (uint i = 0u; i < numNames; i++)
            {
                uint nameRva = _mem.ReadUInt(unchecked(addrNames + (i * 4u)));
                if (nameRva == 0u)
                    continue;

                string funcName = ReadAsciiStringRemote(unchecked(dllBase + nameRva), 160);
                if (string.Equals(funcName, exactName, StringComparison.Ordinal))
                {
                    ushort ord = _mem.ReadUShort(unchecked(addrOrds + (i * 2u)));
                    uint funcRva = _mem.ReadUInt(unchecked(addrFuncs + (ord * 4u)));
                    return funcRva != 0u ? unchecked(dllBase + funcRva) : 0u;
                }
            }

            return 0u;
        }

        private string ReadAsciiStringRemote(uint addr, int maxLen)
        {
            if (addr == 0u || maxLen <= 0)
                return string.Empty;

            var sb = new StringBuilder(maxLen);
            for (int i = 0; i < maxLen; i++)
            {
                byte b = _mem.ReadByte(unchecked(addr + (uint)i));
                if (b == 0)
                    break;
                sb.Append((char)b);
            }

            return sb.ToString();
        }

        private void EnsureSkillDllExports()
        {
            uint dllBase = _mem.GetModuleBaseAddress("ElementSkill.dll");
            if (!MemoryProcess.IsValidPointer(dllBase))
                return;

            if (_cachedSkillDllBase == dllBase && _fnCreateSkill != 0u && _fnReqLvl != 0u)
                return;

            _cachedSkillDllBase = dllBase;
            _fnCreateSkill = GetRemoteExportExact(dllBase, "?Create@ElementSkill@GNET@@SAPAV12@IH@Z");
            _fnReqLvl = GetRemoteExportExact(dllBase, "?GetRequiredLevel@ElementSkill@GNET@@SAHIH@Z");
            _fnReqSp = GetRemoteExportExact(dllBase, "?GetRequiredSp@ElementSkill@GNET@@SAHIH@Z");
            _fnReqMoney = GetRemoteExportExact(dllBase, "?GetRequiredMoney@ElementSkill@GNET@@SAHIH@Z");
            _fnReqBook = GetRemoteExportExact(dllBase, "?GetRequiredBook@ElementSkill@GNET@@SAHIH@Z");
            _fnReqRealm = GetRemoteExportExact(dllBase, "?GetRequiredRealmLevel@ElementSkill@GNET@@SAHIH@Z");
        }

        private static bool IsCultivoCompatible(uint cultivoChar, uint cultivoReq)
        {
            if (cultivoReq == 0u)
                return true;

            if (cultivoReq >= 20u && cultivoReq <= 29u)
                return cultivoChar >= 20u && cultivoChar <= 29u && cultivoChar >= cultivoReq;

            if (cultivoReq >= 30u && cultivoReq <= 39u)
                return cultivoChar >= 30u && cultivoChar <= 39u && cultivoChar >= cultivoReq;

            return cultivoChar >= cultivoReq;
        }

        private bool EvaluatePlayerConditions(
            uint nextLvl,
            uint maxLvl,
            uint reqLvl,
            uint reqSp,
            uint reqMoney,
            uint reqCultivo,
            uint reqClass)
        {
            if (maxLvl > 0u && nextLvl > maxLvl)
                return false;

            int signedClass = unchecked((int)reqClass);
            if (signedClass >= 0 && reqClass != _player.CharClass)
                return false;

            if (_player.Level < reqLvl)
                return false;

            if (_player.Alma < reqSp)
                return false;

            if (_player.Money < reqMoney)
                return false;

            if (!IsCultivoCompatible(_player.Cultivo, reqCultivo))
                return false;

            return true;
        }

        private void ReadSkillVectorFromCt(
            uint pHost,
            Dictionary<uint, uint> map,
            string countNodeKey,
            string arrayBaseNodeKey,
            string slotNodeKey,
            string idNodeKey,
            params string[] lvlNodeKeys)
        {
            uint count = _mem.ReadUIntFromNodeAtBase(pHost, countNodeKey);
            uint arrayPtr = _mem.ReadUIntFromNodeAtBase(pHost, arrayBaseNodeKey);
            var slotNode = _mem.GetNode(slotNodeKey);

            if (count == 0u || count > 500u || !MemoryProcess.IsValidPointer(arrayPtr) || slotNode == null)
                return;

            uint idOff = _mem.GetNodeOffset(idNodeKey);
            uint lvlOff = 0u;
            foreach (string key in lvlNodeKeys)
            {
                if (string.IsNullOrWhiteSpace(key))
                    continue;

                lvlOff = _mem.GetNodeOffset(key);
                if (lvlOff > 0u)
                    break;
            }

            if (lvlOff == 0u)
                return;

            for (uint i = 0u; i < count; i++)
            {
                uint sPtr = _mem.ReadUInt(unchecked(arrayPtr + slotNode.EvaluateFormula(i)));
                if (!MemoryProcess.IsValidPointer(sPtr))
                    continue;

                uint skId = _mem.ReadUInt(unchecked(sPtr + idOff));
                uint skLvl = _mem.ReadUInt(unchecked(sPtr + lvlOff));

                if (skId > 0u && skLvl > 0u)
                {
                    if (!map.TryGetValue(skId, out uint existing) || skLvl > existing)
                        map[skId] = skLvl;
                }
            }
        }

        private Dictionary<uint, uint> MapCharacterSkills(uint pHost)
        {
            var map = new Dictionary<uint, uint>();
            if (!MemoryProcess.IsValidPointer(pHost))
                return map;

            ReadSkillVectorFromCt(
                pHost,
                map,
                "skill_count",
                "skill_array_base",
                "skill_slot_ptr-index-mul-4",
                "skill_id",
                "skill_lvl",
                "skill_level");

            ReadSkillVectorFromCt(
                pHost,
                map,
                "skill_passiva_count",
                "skill_passiva_array_base",
                "skill_passiva_slot_ptr-index-mul-4",
                "skill_passiva_id",
                "skill_passiva_lvl",
                "skill_passiva_level");

            return map;
        }
        public SkillUpgradeInfo GetSkillInfoById(uint skillId, Dictionary<uint, uint> knownSkills = null)
        {
            if (skillId == 0u)
                return null;

            uint pHost = _player.Base;
            if (!MemoryProcess.IsValidPointer(pHost))
                return null;

            EnsureSkillDllExports();
            if (_fnCreateSkill == 0u && _fnReqLvl == 0u)
                return null;

            knownSkills = knownSkills ?? MapCharacterSkills(pHost);
            uint currentLvl = knownSkills.TryGetValue(skillId, out uint lvl) ? lvl : 0u;
            uint nextLvl = currentLvl + 1u;

            string rawAsm = File.ReadAllText(ResolveScriptPath());
            string cleanAsm = Regex.Replace(rawAsm, @"//.*", string.Empty);
            cleanAsm = Regex.Replace(cleanAsm, @"\b(byte|word|dword)\s+ptr\b", "$1", RegexOptions.IgnoreCase);

            uint[] res = _asm.RunRawAssemblyUInts(_mem, allocAddr =>
            {
                uint outAddr = unchecked(allocAddr + (uint)ResultOffset);
                string s = cleanAsm;
                s = s.Replace("{ALLOC_ADDR}", $"0x{allocAddr:X}");
                s = s.Replace("{OUT_ADDR}", $"0x{outAddr:X}");
                s = s.Replace("{SKILL_ID}", $"0x{skillId:X}");
                s = s.Replace("{NEXT_LVL}", $"0x{nextLvl:X}");
                s = s.Replace("{FN_REQ_LVL}", $"0x{_fnReqLvl:X}");
                s = s.Replace("{FN_REQ_SP}", $"0x{_fnReqSp:X}");
                s = s.Replace("{FN_REQ_MONEY}", $"0x{_fnReqMoney:X}");
                s = s.Replace("{FN_REQ_BOOK}", $"0x{_fnReqBook:X}");
                s = s.Replace("{FN_REQ_REALM}", $"0x{_fnReqRealm:X}");
                s = s.Replace("{FN_CREATE_SKILL}", $"0x{_fnCreateSkill:X}");
                return s;
            }, allocSize: 1024, readUIntOffset: ResultOffset, count: ResultCount);

            if (res == null || res.Length < ResultCount)
                return null;

            uint reqLevel = res[0];
            uint reqSp = res[1];
            uint reqMoney = res[2];
            uint reqBook = res[3];
            uint reqRealm = res[4];
            uint reqCultivo = res[5];
            uint maxLevel = res[6];
            uint reqClass = res[7];

            bool available = EvaluatePlayerConditions(
                nextLvl,
                maxLevel,
                reqLevel,
                reqSp,
                reqMoney,
                reqCultivo,
                reqClass);

            return new SkillUpgradeInfo
            {
                SkillId = skillId,
                CurrentLevel = currentLvl,
                NextLevel = nextLvl,
                MaxLevel = maxLevel,
                RequiredClass = reqClass,
                IsAvailable = available,
                RequiredLevel = reqLevel,
                RequiredAlma = reqSp,
                RequiredMoney = reqMoney,
                RequiredBook = reqBook,
                RequiredRealmLevel = reqRealm,
                RequiredCultivo = reqCultivo
            };
        }

        public List<SkillUpgradeInfo> GetAvailableSkills(uint serviceId)
        {
            var result = new List<SkillUpgradeInfo>();
            if (serviceId == 0u)
                return result;

            uint pHost = _player.Base;
            if (!MemoryProcess.IsValidPointer(pHost))
                return result;

            uint servicePtr = _player.GetItemEssenceAddress(serviceId);
            if (!MemoryProcess.IsValidPointer(servicePtr))
                return result;

            var knownSkills = MapCharacterSkills(pHost);

            for (uint i = 0u; i < 256u; i++)
            {
                uint skillId = _mem.ReadUInt(unchecked(servicePtr + 0x44u + (i * 4u)));
                if (skillId == 0u || skillId > 100000u)
                    break;

                var info = GetSkillInfoById(skillId, knownSkills);
                if (info != null && info.IsAvailable)
                    result.Add(info);
            }

            return result;
        }

        public List<SkillUpgradeInfo> GetUpgradeOnlySkills(uint serviceId)
            => GetAvailableSkills(serviceId).Where(s => s.IsUpgradeSkill).ToList();

        public List<SkillUpgradeInfo> GetNewOnlySkills(uint serviceId)
            => GetAvailableSkills(serviceId).Where(s => s.IsNewSkill).ToList();

        public bool HasEnoughResources(SkillUpgradeInfo info)
        {
            if (info == null)
                return false;

            return _player.Alma >= info.RequiredAlma && _player.Money >= info.RequiredMoney;
        }

        public bool BuySkillIfAffordable(uint skillId, int delayAfterBuyMs = 300)
        {
            var info = GetSkillInfoById(skillId);
            if (info == null || !info.IsAvailable)
                return false;

            if (!HasEnoughResources(info))
                return false;

            bool bought = _player.BuySkill(skillId);
            if (bought && delayAfterBuyMs > 0)
                Thread.Sleep(delayAfterBuyMs);

            return bought;
        }

        public int BuySkills(uint serviceId, SkillBuyFilter filter = SkillBuyFilter.AllAvailable, int delayAfterBuyMs = 300)
        {
            List<SkillUpgradeInfo> candidates;
            switch (filter)
            {
                case SkillBuyFilter.OnlyUpdates:
                    candidates = GetUpgradeOnlySkills(serviceId);
                    break;
                case SkillBuyFilter.OnlyNew:
                    candidates = GetNewOnlySkills(serviceId);
                    break;
                default:
                    candidates = GetAvailableSkills(serviceId);
                    break;
            }

            int boughtCount = 0;
            foreach (var skill in candidates)
            {
                if (_player.Alma < skill.RequiredAlma || _player.Money < skill.RequiredMoney)
                    continue;

                if (_player.BuySkill(skill.SkillId))
                {
                    boughtCount++;
                    if (delayAfterBuyMs > 0)
                        Thread.Sleep(delayAfterBuyMs);
                }
            }

            return boughtCount;
        }

        public sealed class SkillPreferenceStatus
        {
            public uint ServiceId { get; set; }
            public uint SkillId { get; set; }
            public bool BelongsToService { get; set; }
            public bool MeetsRequirements => Info != null && Info.IsAvailable;
            public bool HasEnoughResources { get; set; }
            public bool IsReadyToBuy => BelongsToService && MeetsRequirements && HasEnoughResources;
            public SkillUpgradeInfo Info { get; set; }
        }

        private bool IsSkillInService(uint servicePtr, uint skillId)
        {
            if (!MemoryProcess.IsValidPointer(servicePtr) || skillId == 0u)
                return false;

            for (uint i = 0u; i < 256u; i++)
            {
                uint id = _mem.ReadUInt(unchecked(servicePtr + 0x44u + (i * 4u)));
                if (id == 0u || id > 100000u)
                    break;

                if (id == skillId)
                    return true;
            }

            return false;
        }

        public SkillPreferenceStatus GetSkillPreference(uint essenceId, uint skillId)
        {
            var status = new SkillPreferenceStatus
            {
                ServiceId = essenceId,
                SkillId = skillId,
                BelongsToService = false,
                HasEnoughResources = false,
                Info = null
            };

            if (essenceId == 0u || skillId == 0u)
                return status;

            uint pHost = _player.Base;
            if (!MemoryProcess.IsValidPointer(pHost))
                return status;

            uint servicePtr = _player.GetItemEssenceAddress(essenceId);
            if (!MemoryProcess.IsValidPointer(servicePtr))
                return status;

            status.BelongsToService = IsSkillInService(servicePtr, skillId);
            if (!status.BelongsToService)
                return status;

            var knownSkills = MapCharacterSkills(pHost);
            var info = GetSkillInfoById(skillId, knownSkills);
            status.Info = info;

            if (info == null)
                return status;

            status.HasEnoughResources = HasEnoughResources(info);
            return status;
        }

        public bool CanBuyPreferredSkill(uint essenceId, uint skillId)
        {
            return GetSkillPreference(essenceId, skillId).IsReadyToBuy;
        }
    }

    public partial class PlayerCore
    {
        private SkillUpgradeService _skillUpgradeService;

        public SkillUpgradeService SkillUpgradeModule
            => _skillUpgradeService ?? (_skillUpgradeService = new SkillUpgradeService(this, _mem, _asm));

        
    }
}