using System;
using System.Collections.Generic;
using System.IO;

namespace Full_Bot
{
    public class PlayerMountFunctions
    {
        private const string ScriptsFolder = "Scripts";
        private const string SummonScriptFileName = "SummonMount.asm";
        private const string StoreScriptFileName = "StoreMount.asm";

        private readonly MemoryProcess _mem;
        private readonly AsmRunner _asm;

        public PlayerMountFunctions(MemoryProcess mem, AsmRunner asm)
        {
            _mem = mem ?? throw new ArgumentNullException(nameof(mem));
            _asm = asm ?? throw new ArgumentNullException(nameof(asm));
        }

        private static string ResolveScriptPath(string fileName)
        {
            string baseDirPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ScriptsFolder, fileName);
            if (File.Exists(baseDirPath))
                return baseDirPath;

            return Path.Combine(ScriptsFolder, fileName);
        }

        public void Summon(uint mountIndex)
        {
            var vars = new Dictionary<string, uint>
            {
                { "MOUNT_INDEX", mountIndex }
            };

            _asm.RunScript(_mem, ResolveScriptPath(SummonScriptFileName), vars);
        }

        public void Store()
        {
            _asm.RunScript(_mem, ResolveScriptPath(StoreScriptFileName));
        }
    }

    public partial class PlayerCore
    {
        private PlayerMountFunctions _mount;

        public PlayerMountFunctions MountModule
        {
            get
            {
                if (_mount == null)
                    _mount = new PlayerMountFunctions(_mem, _asm);
                return _mount;
            }
        }

        public void SummonMount(uint mountIndex = 0u)
        {
            MountModule.Summon(mountIndex);
        }

        public void StoreMount()
        {
            MountModule.Store();
        }
    }
}