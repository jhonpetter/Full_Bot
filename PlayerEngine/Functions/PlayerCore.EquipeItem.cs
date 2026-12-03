using System;
using System.Collections.Generic;
using System.IO;

namespace Full_Bot
{
    public class PlayerEquipFunctions
    {
        private const string ScriptsFolder = "Scripts";
        private const string EquipScriptFile = "EquipItem.asm";

        private readonly MemoryProcess _mem;
        private readonly AsmRunner _asm;
        private readonly PlayerCore _player;

        public PlayerEquipFunctions(MemoryProcess mem, AsmRunner asm, PlayerCore player)
        {
            _mem = mem ?? throw new ArgumentNullException(nameof(mem));
            _asm = asm ?? throw new ArgumentNullException(nameof(asm));
            _player = player ?? throw new ArgumentNullException(nameof(player));
        }

        private static string ResolveScriptPath(string fileName)
        {
            string baseDirPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ScriptsFolder, fileName);
            if (File.Exists(baseDirPath))
                return baseDirPath;

            return Path.Combine(ScriptsFolder, fileName);
        }

        public bool EquipeItem(uint bagIndex, uint equipIndex)
        {
            if (_mem == null || _asm == null || _player == null)
                return false;

            if (!MemoryProcess.IsValidPointer(_player.Base))
                return false;

            if (bagIndex > 255u || equipIndex > 255u)
                return false;

            string scriptPath = ResolveScriptPath(EquipScriptFile);
            if (!File.Exists(scriptPath))
                return false;

            var vars = new Dictionary<string, uint>
            {
                { "BAG_INDEX", bagIndex },
                { "EQUIP_INDEX", equipIndex }
            };

            _asm.RunScript(_mem, scriptPath, vars);
            return true;
        }
    }

    public partial class PlayerCore
    {
        private PlayerEquipFunctions _equipFunctions;

        public PlayerEquipFunctions Equip
        {
            get
            {
                if (_equipFunctions == null)
                    _equipFunctions = new PlayerEquipFunctions(_mem, _asm, this);
                return _equipFunctions;
            }
        }

        
    }
}