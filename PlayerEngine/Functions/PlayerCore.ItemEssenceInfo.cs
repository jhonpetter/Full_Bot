using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Full_Bot
{
    public class ItemEssenceLookup
    {
        private readonly MemoryProcess _mem;
        private readonly AsmRunner _asm;

        public ItemEssenceLookup(MemoryProcess mem, AsmRunner asm)
        {
            _mem = mem ?? throw new ArgumentNullException(nameof(mem));
            _asm = asm ?? throw new ArgumentNullException(nameof(asm));
        }

        public uint GetItemEssenceAddress(uint itemId)
        {
            if (itemId == 0u) return 0u;

            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Scripts", "GetItemEssence.asm");
            if (!File.Exists(path)) path = Path.Combine("Scripts", "GetItemEssence.asm");

            string raw = File.ReadAllText(path);

            return _asm.RunRawAssembly(_mem, allocAddr =>
            {
                string s = Regex.Replace(raw, @"//.*", string.Empty);
                s = Regex.Replace(s, @"\b(byte|word|dword)\s+ptr\b", "$1", RegexOptions.IgnoreCase);
                s = s.Replace("{ALLOC_ADDR}", $"0x{allocAddr:X}");
                s = s.Replace("{ESSENCE_ITEM_ID}", $"0x{itemId:X}");
                return s;
            }, readUIntOffset: 2);
        }
    }
    public partial class PlayerCore
    {
        private ItemEssenceLookup _essenceLookup;

        

    }
}
