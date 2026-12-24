using System;
using System.Linq;
using CriticalImpulse.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CriticalImpulse.Presentation
{
    internal sealed class DuelModulesView
    {
        private const int SlotCount = MatchEngine.InventoryCapacity;

        private readonly Slot[] playerSlots;
        private readonly Slot[] opponentSlots;
        private readonly Text detail;
        private readonly Text reading;
        private readonly Text playerHeader;
        private readonly Text opponentHeader;
        private Slot detailSlot;

        public DuelModulesView(Transform table, Font font, Action<int> use)
        {
            detail = UiWidgets.Label(table, font, "ModuleDetail",
                string.Empty, 400, 221, 800, 54, 18);
            reading = UiWidgets.Label(table, font, "PlayerModuleReading",
                string.Empty, 400, 272, 800, 28, 17);
            reading.color = UiStyle.Player;
            var sprite = UiWidgets.LoadSprite("module");
            Transform player = table.Find("LeftModules");
            Transform opponent = table.Find("RightModules");
            playerHeader = player.Find("ModulesLabel").GetComponent<Text>();
            opponentHeader = opponent.Find("ModulesLabel").GetComponent<Text>();
            playerSlots = CreateSlots(player, font, sprite, use);
            opponentSlots = CreateSlots(opponent, font, sprite, null);
        }

        public void Show(MatchEngine match, bool canAct)
        {
            DrawSlots(match, match.Player, playerSlots, playerHeader, canAct);
            DrawSlots(match, match.Opponent, opponentSlots, opponentHeader,
                canAct);
            reading.text = match.ModuleReading(match.Player);
            if (detailSlot != null) Preview(detailSlot);
        }

        public void Clear()
        {
            detailSlot = null;
            detail.text = string.Empty;
            reading.text = string.Empty;
        }

        public string AvailableModuleDetails() =>
            string.Join("\n", playerSlots.Where(slot => slot.CanUse)
                .Select(slot => slot.Detail.TrimEnd()).Distinct());

        private Slot[] CreateSlots(Transform panel, Font font, Sprite sprite,
            Action<int> use)
        {
            var slots = new Slot[SlotCount];
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                panel.Find($"Slot{i + 1}").gameObject.SetActive(false);
                var button = UiWidgets.Button(panel, font,
                    $"Module{i + 1}", string.Empty, 10 + i * 95, 34, 88, 75);
                var label = button.GetComponentInChildren<Text>(true);
                UiWidgets.Place(label.rectTransform, 3, 29, 82, 44);
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 11;
                label.resizeTextMaxSize = 14;
                var icon = UiWidgets.Image(button.transform, "ModuleIcon",
                    31, 5, 26, 26, Color.white);
                icon.sprite = sprite;
                icon.preserveAspect = true;
                var slot = new Slot(button, label, icon);
                slots[i] = slot;
                button.onClick.AddListener(() =>
                {
                    Preview(slot);
                    if (slot.CanUse) use?.Invoke(index);
                });
                RegisterPreview(button.gameObject, slot);
            }

            return slots;
        }

        private void RegisterPreview(GameObject button, Slot slot)
        {
            var events = button.AddComponent<EventTrigger>();
            AddTrigger(events, EventTriggerType.PointerEnter,
                () => Preview(slot));
            AddTrigger(events, EventTriggerType.Select, () => Preview(slot));
            AddTrigger(events, EventTriggerType.PointerExit,
                () => ClearPreview(slot));
            AddTrigger(events, EventTriggerType.Deselect,
                () => ClearPreview(slot));
        }

        private static void AddTrigger(EventTrigger events,
            EventTriggerType kind, Action action)
        {
            var entry = new EventTrigger.Entry { eventID = kind };
            entry.callback.AddListener(_ => action());
            events.triggers.Add(entry);
        }

        private void Preview(Slot slot)
        {
            detailSlot = slot;
            detail.text = slot.Detail ?? string.Empty;
        }

        private void ClearPreview(Slot slot)
        {
            if (detailSlot != slot) return;
            detailSlot = null;
            detail.text = string.Empty;
        }

        private static void DrawSlots(MatchEngine match, Participant participant,
            Slot[] slots, Text header, bool canAct)
        {
            var inventory = participant.Inventory;
            header.text = $"Модули  {inventory.Count}/{SlotCount}";
            bool player = participant == match.Player;
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                bool occupied = i < inventory.Count;
                slot.Button.interactable = occupied && canAct;
                if (!occupied)
                {
                    slot.Label.text = "Свободно";
                    slot.Detail = null;
                    slot.CanUse = false;
                    slot.Icon.color = UiStyle.Muted;
                    continue;
                }

                IModule module = ModuleCatalog.Get(inventory[i]);
                string reason = player
                    ? match.ModuleUnavailableReason(participant, i)
                    : "Модуль Вольта.";
                slot.CanUse = canAct && player && string.IsNullOrEmpty(reason);
                slot.Label.text = module.Name;
                slot.Detail = $"<b>{module.Name}</b> • {module.Description}" +
                    $"\n{reason}";
                var tint = player ? UiStyle.Player : UiStyle.Opponent;
                UiStyle.SetSelected(slot.Button, slot.CanUse, tint);
                slot.Icon.color = slot.CanUse || !player
                    ? tint : UiStyle.Muted;
            }
        }
    }
}
