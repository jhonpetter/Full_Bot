using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Full_Bot
{
    public sealed class NpcBuyAndEquipModule
    {
        private readonly PlayerCore _player;

        public NpcBuyAndEquipModule(PlayerCore player)
        {
            _player = player ?? throw new ArgumentNullException(nameof(player));
        }

        private bool IsDialogOpen() => _player.NpcDialogIsOpen != 0u;

        private bool GarantirDialogoNpc(uint npcServerId)
        {
            if (npcServerId == 0u)
                return false;

            if (_player.TargetId != npcServerId)
            {
                _player.SelectTargetById(npcServerId);
                Thread.Sleep(1000); // 1s para o servidor aceitar o target
            }

            if (!IsDialogOpen())
            {
                _player.OpenDialogWithNpcId(npcServerId);
                Thread.Sleep(1000); // 1s para o servidor abrir a janela do NPC
            }

            return IsDialogOpen();
        }

        private int AguardarItemNoPrimeiroSlotVazio(uint itemId, HashSet<int> slotsOcupadosAntes, int maxWaitMs = 3000)
        {
            const int pollMs = 150;
            int elapsed = 0;

            while (elapsed < maxWaitMs)
            {
                Thread.Sleep(pollMs);
                elapsed += pollMs;

                var bagItems = _player.GetBagItems();
                if (bagItems == null)
                    continue;

                // Equipamentos não acumulam: vão para um slot que não tinha esse item antes
                var novoItem = bagItems.FirstOrDefault(i =>
                    i != null &&
                    i.ItemId == itemId &&
                    !slotsOcupadosAntes.Contains(i.Slot));

                if (novoItem != null)
                    return novoItem.Slot;
            }

            return -1;
        }

        public bool BuyAndEquipCandidate(
            NpcUpgradeCandidate candidate,
            int equiped_index,
            bool closeDialogAfter = false)
        {
            if (candidate == null || candidate.ItemId == 0u || candidate.FlatSlotIndex < 0)
                return false;

            if (!GarantirDialogoNpc(candidate.NpcServerId))
                return false;

            // Guarda os slots que já tinham esse ItemId antes da compra
            var slotsComMesmoIdAntes = new HashSet<int>(
                (_player.GetBagItems() ?? new List<InventoryItemInfo>())
                    .Where(i => i != null && i.ItemId == candidate.ItemId)
                    .Select(i => i.Slot));

            uint slotIndex = (uint)candidate.FlatSlotIndex;
            bool comprou = _player.BuyItem(candidate.ItemId, 1u, slotIndex);
            if (!comprou)
                return false;

            // Aguarda até 3s para o item aparecer em um slot vazio da bag
            int bagSlot = AguardarItemNoPrimeiroSlotVazio(candidate.ItemId, slotsComMesmoIdAntes, 3000);
            if (bagSlot < 0)
                return false;

            bool equipou = _player.EquipeItem((uint)bagSlot, (uint)equiped_index);
            if (!equipou)
                return false;

            // Aguarda 1s para o servidor refletir o equipamento no slot
            Thread.Sleep(1000);

            if (closeDialogAfter && IsDialogOpen())
                _player.CloseNpcDialogWindow();

            var equipadoAtual = _player.GetEquippedItemsDetailed()?
                .FirstOrDefault(e => e != null && e.SlotIndex == equiped_index);

            return equipadoAtual != null && equipadoAtual.ItemId == candidate.ItemId;
        }
        public bool BuyAndEquipUpgrade(
            int equiped_index,
            int item_type,
            uint item_major,
            int char_type,
            int[] slots_range = null,
            bool closeDialogAfter = false)
        {
            NpcUpgradeCandidate candidate = _player.FindBestNpcUpgradeCandidate(
                equiped_index,
                item_type,
                item_major,
                char_type,
                slots_range);

            if (candidate == null)
                return false;

            return BuyAndEquipCandidate(candidate, equiped_index, closeDialogAfter);
        }
    }

    public partial class PlayerCore
    {
        private NpcBuyAndEquipModule _buyAndEquipModule;

        private NpcBuyAndEquipModule BuyAndEquipHandler
            => _buyAndEquipModule ?? (_buyAndEquipModule = new NpcBuyAndEquipModule(this));

        public bool BuyAndEquipCandidate(
            NpcUpgradeCandidate candidate,
            int equiped_index,
            bool closeDialogAfter = false)
        {
            return BuyAndEquipHandler.BuyAndEquipCandidate(
                candidate,
                equiped_index,
                closeDialogAfter);
        }

        
    }
}