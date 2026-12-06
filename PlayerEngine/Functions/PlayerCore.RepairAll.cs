using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace Full_Bot
{
    public class RepairAll
    {
        private const string ScriptsFolder = "Scripts";
        private const string ScriptFileName = "RepairAll.asm";

        private readonly MemoryProcess _mem;
        private readonly AsmRunner _asm;

        public RepairAll(MemoryProcess mem, AsmRunner asm)
        {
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

        public void Execute()
        {
            var vars = new Dictionary<string, uint>
            {
                { "OPCODE_REPAIR_ALL", 0x25u },
                { "REPAIR_FIELD_A", 0x03u },
                { "REPAIR_FIELD_B", 0x06u },
                { "REPAIR_PARAM_FF", 0xFFFFFFFFu }
            };

            _asm.RunScript(_mem, ResolveScriptPath(), vars);
        }

        public void ExecuteWithNpc(PlayerCore player, uint? npcServerId = null, bool closeDialogAfter = false, int waitAfterMs = 1000)
        {
            if (player == null)
                throw new ArgumentNullException(nameof(player));

            if (npcServerId.HasValue && npcServerId.Value != 0u)
            {
                uint id = npcServerId.Value;

                if (player.TargetId != id)
                {
                    player.SelectTargetById(id);
                    Thread.Sleep(1000); // 1s para o servidor aceitar o target
                }

                if (player.NpcDialogIsOpen == 0u)
                {
                    player.OpenDialogWithNpcId(id);
                    Thread.Sleep(1000); // 1s para o servidor abrir a janela do NPC
                }
            }

            Execute();

            if (waitAfterMs > 0)
                Thread.Sleep(waitAfterMs);

            if (closeDialogAfter && player.NpcDialogIsOpen != 0u)
                player.CloseNpcDialogWindow();
        }
    }
    public partial class PlayerCore
    {
        private RepairAll _repairAll;

        public RepairAll RepairAllModule
        {
            get
            {
                if (_repairAll == null)
                    _repairAll = new RepairAll(_mem, _asm);
                return _repairAll;
            }
        }

        
    }
}