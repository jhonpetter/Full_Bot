using System;
using System.Collections.Generic;
using System.IO;

namespace Full_Bot
{
    public class PlayerStatusPointsFunctions
    {
        private const string ScriptsFolder = "Scripts";
        private const string ScriptFileName = "DistributeStatusPoints.asm";

        private readonly MemoryProcess _mem;
        private readonly AsmRunner _asm;

        public PlayerStatusPointsFunctions(MemoryProcess mem, AsmRunner asm)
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

        public bool Distribute(PlayerCore player, uint con = 0u, uint intPoints = 0u, uint str = 0u, uint dex = 0u)
        {
            uint totalRequested = con + intPoints + str + dex;
            if (totalRequested == 0u)
                return false;

            uint available = player != null
                ? player.AvailablePoints
                : _mem.ReadUIntFromNodeAtBase(0u, "player_points_disponible");

            if (available == 0u || totalRequested > available)
                return false;

            var vars = new Dictionary<string, uint>
            {
                { "POINTS_CON", con },
                { "POINTS_INT", intPoints },
                { "POINTS_FOR", str },
                { "POINTS_DES", dex }
            };

            _asm.RunScript(_mem, ResolveScriptPath(), vars);
            return true;
        }
    }

    public partial class PlayerCore
    {
        private PlayerStatusPointsFunctions _statusPoints;

        public PlayerStatusPointsFunctions StatusPointsModule
        {
            get
            {
                if (_statusPoints == null)
                    _statusPoints = new PlayerStatusPointsFunctions(_mem, _asm);
                return _statusPoints;
            }
        }

        public bool DistributeStatusPoints(uint con = 0u, uint intPoints = 0u, uint str = 0u, uint dex = 0u)
        {
            return StatusPointsModule.Distribute(this, con, intPoints, str, dex);
        }
    }
}