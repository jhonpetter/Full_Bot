using System;
using System.Collections.Generic;
using System.IO;

namespace Full_Bot
{
    public sealed class BuySkillExecutor
    {
        private const string ScriptsFolder = "Scripts";
        private const string ScriptFileName = "BuySkill.asm";

        private readonly MemoryProcess _mem;
        private readonly AsmRunner _asm;

        public BuySkillExecutor(MemoryProcess mem, AsmRunner asm)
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

        public bool Execute(uint skillId)
        {
            if (skillId == 0u)
                return false;

            var vars = new Dictionary<string, uint>
            {
                { "SKILL_ID", skillId }
            };

            _asm.RunScript(_mem, ResolveScriptPath(), vars);
            return true;
        }
    }

    public partial class PlayerCore
    {
        private BuySkillExecutor _buySkillExecutor;

        public BuySkillExecutor BuySkillModule
            => _buySkillExecutor ?? (_buySkillExecutor = new BuySkillExecutor(_mem, _asm));

        
    }
}