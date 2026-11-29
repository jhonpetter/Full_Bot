using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Full_Bot
{
    public enum ResurrectionOption
    {
        None = 0,
        ByEP = 1,
        ByItem = 2,
        ToCity = 3
    }

    public class ResurrectionButtonInfo
    {
        public ResurrectionOption Option { get; set; }
        public string NodePrefix { get; set; }
        public uint ButtonPtr { get; set; }
        public string ButtonName { get; set; }
        public bool IsActive { get; set; }
    }

    public class PlayerResurrection
    {
        private const string ScriptsFolder = "Scripts";
        private const string ScriptFileName = "Resurrection.asm";

        private const string WindowNodeKey = "GameUi_Resurrection";
        private const string WindowShowNodeKey = "GameUi_ResurrectionShow";
        private const string DialogFuncNodeKey = "GameUi_Current_DialogShow_function";

        private const string BtnByEpKey = "GameUi_Resurrection_Btn_ByEP";
        private const string BtnByItemKey = "GameUi_Resurrection_Btn_ByItem";
        private const string BtnToCityKey = "GameUi_Resurrection_Btn_ToCity";

        private readonly MemoryProcess _mem;
        private readonly AsmRunner _asm;
        private readonly PlayerCore _player;

        public PlayerResurrection(MemoryProcess mem, AsmRunner asm, PlayerCore player)
        {
            _mem = mem ?? throw new ArgumentNullException(nameof(mem));
            _asm = asm ?? throw new ArgumentNullException(nameof(asm));
            _player = player ?? throw new ArgumentNullException(nameof(player));
        }

        private static string ResolveScriptTemplatePath()
        {
            string baseDirPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ScriptsFolder, ScriptFileName);
            if (File.Exists(baseDirPath))
                return baseDirPath;

            return Path.Combine(ScriptsFolder, ScriptFileName);
        }

        public bool IsResurrectionWindowOpen()
        {
            if (_mem == null)
                return false;

            uint windowPtr = ResolveResurrectionWindowPtr();
            if (!MemoryProcess.IsValidPointer(windowPtr))
                return false;

            var showNode = _mem.GetNode(WindowShowNodeKey);
            if (showNode == null)
                return false;

            uint showOff = _mem.GetNodeOffset(WindowShowNodeKey);
            uint addr = showOff != 0u
                ? unchecked(windowPtr + showOff)
                : _mem.ResolveNodeAddress(showNode, dereferenceLastPointer: false);

            if (addr == 0u)
                return false;

            return (_mem.ReadByte(addr) & 0x01) != 0;
        }

        public ResurrectionButtonInfo GetPreferredResurrectionButton()
        {
            if (_mem == null)
                return null;

            uint windowPtr = ResolveResurrectionWindowPtr();
            if (!MemoryProcess.IsValidPointer(windowPtr))
                return null;

            // Preferência: 1º EP -> 2º Item -> 3º Cidade mais próxima
            ResurrectionButtonInfo byEp = ReadButtonInfo(windowPtr, ResurrectionOption.ByEP, BtnByEpKey);
            if (byEp != null && byEp.IsActive && !string.IsNullOrWhiteSpace(byEp.ButtonName))
                return byEp;

            ResurrectionButtonInfo byItem = ReadButtonInfo(windowPtr, ResurrectionOption.ByItem, BtnByItemKey);
            if (byItem != null && byItem.IsActive && !string.IsNullOrWhiteSpace(byItem.ButtonName))
                return byItem;

            ResurrectionButtonInfo toCity = ReadButtonInfo(windowPtr, ResurrectionOption.ToCity, BtnToCityKey);
            if (toCity != null && toCity.IsActive && !string.IsNullOrWhiteSpace(toCity.ButtonName))
                return toCity;

            return null;
        }
        public bool Execute(ResurrectionOption? forcedOption = null)
        {
            if (_mem == null || _asm == null)
                return false;

            if (!IsResurrectionWindowOpen())
                return false;

            uint windowPtr = ResolveResurrectionWindowPtr();
            if (!MemoryProcess.IsValidPointer(windowPtr))
                return false;

            ResurrectionButtonInfo chosenBtn = null;
            ResurrectionOption targetOption = forcedOption.GetValueOrDefault(ResurrectionOption.None);

            if (targetOption != ResurrectionOption.None)
            {
                if (targetOption == ResurrectionOption.ByEP)
                    chosenBtn = ReadButtonInfo(windowPtr, ResurrectionOption.ByEP, BtnByEpKey);
                else if (targetOption == ResurrectionOption.ByItem)
                    chosenBtn = ReadButtonInfo(windowPtr, ResurrectionOption.ByItem, BtnByItemKey);
                else if (targetOption == ResurrectionOption.ToCity)
                    chosenBtn = ReadButtonInfo(windowPtr, ResurrectionOption.ToCity, BtnToCityKey);

                if (chosenBtn == null || !chosenBtn.IsActive || string.IsNullOrWhiteSpace(chosenBtn.ButtonName))
                    return false;
            }
            else
            {
                chosenBtn = GetPreferredResurrectionButton();
            }

            if (chosenBtn == null || string.IsNullOrWhiteSpace(chosenBtn.ButtonName))
                return false;

            uint dialogFnOff = _mem.GetNodeOffset(DialogFuncNodeKey);
            if (dialogFnOff == 0u)
                return false;

            string templatePath = ResolveScriptTemplatePath();
            if (!File.Exists(templatePath))
                return false;

            byte[] asciiBytes = Encoding.ASCII.GetBytes(chosenBtn.ButtonName.Trim());
            if (asciiBytes.Length == 0)
                return false;

            string dbHexBytes = string.Join(", ", asciiBytes.Select(b => "0x" + b.ToString("X2")));
            string asmSource = File.ReadAllText(templatePath).Replace("{BTN_NAME_BYTES}", dbHexBytes);

            string tempAsmPath = Path.Combine(Path.GetTempPath(), "Resurrection_" + Guid.NewGuid().ToString("N") + ".asm");
            try
            {
                File.WriteAllText(tempAsmPath, asmSource, Encoding.ASCII);

                var vars = new Dictionary<string, uint>
                {
                    { "WINDOW_PTR", windowPtr },
                    { "DIALOG_FN_OFF", dialogFnOff }
                };

                _asm.RunScript(_mem, tempAsmPath, vars);
                return true;
            }
            finally
            {
                try
                {
                    if (File.Exists(tempAsmPath))
                        File.Delete(tempAsmPath);
                }
                catch
                {
                }
            }
        }

        private ResurrectionButtonInfo ReadButtonInfo(uint windowPtr, ResurrectionOption option, string btnNodeKey)
        {
            var btnNode = _mem.GetNode(btnNodeKey);
            if (btnNode == null)
                return null;

            uint btnOff = _mem.GetNodeOffset(btnNodeKey);
            uint btnPtr = btnOff != 0u
                ? _mem.ReadUInt(unchecked(windowPtr + btnOff))
                : _mem.ResolveNodeAddress(btnNode, dereferenceLastPointer: true);

            if (!MemoryProcess.IsValidPointer(btnPtr))
                return null;

            string activedKey = btnNodeKey + "_Actived";
            string nameKey = btnNodeKey + "_name";

            bool isActive = ReadButtonActived(btnPtr, activedKey);
            string btnName = ReadButtonAsciiName(btnPtr, nameKey);

            return new ResurrectionButtonInfo
            {
                Option = option,
                NodePrefix = btnNodeKey,
                ButtonPtr = btnPtr,
                ButtonName = btnName,
                IsActive = isActive
            };
        }

        private bool ReadButtonActived(uint btnPtr, string activedNodeKey)
        {
            if (_mem == null || !MemoryProcess.IsValidPointer(btnPtr) || string.IsNullOrWhiteSpace(activedNodeKey))
                return false;

            var activedNode = _mem.GetNode(activedNodeKey);
            if (activedNode == null)
                return false;

            // Tenta obter os offsets locais configurados no nó (ex.: 0x7E)
            uint[] localOffs = activedNode.GetLocalOffsetsUInt();
            if (localOffs != null && localOffs.Length > 0)
            {
                // Se houver cadeia de ponteiros local (mais de 1 offset), resolve com _mem.ResolvePointer
                if (localOffs.Length > 1)
                {
                    uint chainedAddr = _mem.ResolvePointer(btnPtr, localOffs);
                    if (MemoryProcess.IsValidPointer(chainedAddr))
                        return _mem.ReadUShort(chainedAddr) != 0;
                }

                // Caso comum (1 offset local, ex.: +0x7E no struct do botão)
                uint directLocalAddr = unchecked(btnPtr + localOffs[0]);
                if (MemoryProcess.IsValidPointer(directLocalAddr))
                    return _mem.ReadUShort(directLocalAddr) != 0;
            }

            // Fallback usando GetNodeOffset caso o nó exponha o offset diretamente
            uint singleOff = _mem.GetNodeOffset(activedNodeKey);
            if (singleOff != 0u)
            {
                uint offAddr = unchecked(btnPtr + singleOff);
                if (MemoryProcess.IsValidPointer(offAddr))
                    return _mem.ReadUShort(offAddr) != 0;
            }

            return false;
        }

        private string ReadButtonAsciiName(uint btnPtr, string nameNodeKey)
        {
            var nameNode = _mem.GetNode(nameNodeKey);
            if (nameNode == null)
                return string.Empty;

            uint strPtr = 0u;
            uint[] localOffs = nameNode.GetLocalOffsetsUInt();
            if (localOffs != null && localOffs.Length > 0)
            {
                uint ptrAddr = _mem.ResolvePointer(btnPtr, localOffs);
                if (MemoryProcess.IsValidPointer(ptrAddr))
                    strPtr = _mem.ReadUInt(ptrAddr);
            }

            if (!MemoryProcess.IsValidPointer(strPtr))
            {
                uint off = _mem.GetNodeOffset(nameNodeKey);
                if (off != 0u)
                    strPtr = _mem.ReadUInt(unchecked(btnPtr + off));
            }

            if (!MemoryProcess.IsValidPointer(strPtr))
                return string.Empty;

            var bytes = new List<byte>(32);
            for (uint i = 0u; i < 64u; i++)
            {
                byte b = _mem.ReadByte(unchecked(strPtr + i));
                if (b == 0)
                    break;
                if (b >= 0x20 && b <= 0x7E)
                    bytes.Add(b);
            }

            return bytes.Count > 0 ? Encoding.ASCII.GetString(bytes.ToArray()).Trim() : string.Empty;
        }

        private uint ResolveResurrectionWindowPtr()
        {
            var resNode = _mem.GetNode(WindowNodeKey);
            if (resNode == null)
                return 0u;

            uint ptr = _mem.ResolveNodeAddress(resNode, dereferenceLastPointer: true);
            if (MemoryProcess.IsValidPointer(ptr))
                return ptr;

            uint altPtr = _mem.GetNodeAddressByKey(WindowNodeKey);
            return MemoryProcess.IsValidPointer(altPtr) ? altPtr : 0u;
        }
    }

    public partial class PlayerCore
    {
        private PlayerResurrection _resurrection;

        public PlayerResurrection ResurrectionModule
        {
            get
            {
                if (_resurrection == null)
                    _resurrection = new PlayerResurrection(_mem, _asm, this);
                return _resurrection;
            }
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
    }
}