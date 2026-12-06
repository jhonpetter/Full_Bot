using System;
using System.IO;
using System.Text.RegularExpressions;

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

        /// <summary>
        /// Retorna [0] = uint essence_address e [1] = uint (representando int data_type, cast via (int)res[1]).
        /// </summary>
        public uint[] GetItemEssenceData(uint itemId)
        {
            if (itemId == 0u)
                return new uint[] { 0u, unchecked((uint)-1) };

            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Scripts", "GetItemEssence.asm");
            if (!File.Exists(path)) path = Path.Combine("Scripts", "GetItemEssence.asm");

            string raw = File.ReadAllText(path);

            return _asm.RunRawAssemblyUInts(_mem, allocAddr =>
            {
                string s = Regex.Replace(raw, @"//.*", string.Empty);
                s = Regex.Replace(s, @"\b(byte|word|dword)\s+ptr\b", "$1", RegexOptions.IgnoreCase);
                s = s.Replace("{ALLOC_ADDR}", $"0x{allocAddr:X}");
                s = s.Replace("{ESSENCE_ITEM_ID}", $"0x{itemId:X}");
                return s;
            }, readUIntOffset: 2, count: 2);
        }

        public uint GetItemEssenceAddress(uint itemId)
        {
            uint[] data = GetItemEssenceData(itemId);
            return data.Length > 0 ? data[0] : 0u;
        }
    }

    public partial class PlayerCore
    {
        private ItemEssenceLookup _essenceLookup;

        private ItemEssenceLookup EssenceLookup
        {
            get
            {
                if (_essenceLookup == null)
                    _essenceLookup = new ItemEssenceLookup(_mem, _asm);
                return _essenceLookup;
            }
        }

        
    }
}