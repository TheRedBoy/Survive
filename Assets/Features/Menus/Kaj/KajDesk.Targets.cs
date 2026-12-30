using System;
using Survive.Shelter;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Survive.Menus
{
    public sealed partial class KajDesk
    {
        private RectTransform[] _outlines;
        private RectTransform[] _balconies;

        private RoomSlotView[] _views;
        public Rect BalconyBounds(int index) => Game.Shell.BalconyBounds(_views[index]);
        public Rect RoomBounds(int index)
        {
            var room = _views[index].WorldBounds;
            if (Game.Shelter.Slots[index].Definition.HasBalcony)
                room.xMax = BalconyBounds(index).xMin;
            return room;
        }

        private void BindRoomMarkers()
        {
            int count = Game.Shelter.Slots.Count;
            int authored = Floors.Length;
            for (int i = count; i < authored; i++)
            {
                Floors[i].Button.gameObject.SetActive(false);
                RoomSigns[i].gameObject.SetActive(false);
            }
            Array.Resize(ref Floors, count);
            Array.Resize(ref RoomTargets, count);
            Array.Resize(ref RoomSigns, count);
            for (int i = authored; i < count; i++)
            {
                var badge = Instantiate(Floors[0].Button, Markers.transform);
                Floors[i] = new Control { Button = badge, Label = badge.GetComponentInChildren<TMP_Text>() };
                RoomTargets[i] = (RectTransform)badge.transform.GetChild(RoomTargets[0].GetSiblingIndex());
                RoomSigns[i] = Instantiate(RoomSigns[0], Markers.transform);
            }

            _views = new RoomSlotView[count];
            _outlines = new RectTransform[Floors.Length];
            _balconies = new RectTransform[Floors.Length];
            bool selected = false;
            for (int i = 0; i < Floors.Length; i++)
            {
                int index = i;
                var slot = Game.Shelter.Slots[i];
                _views[i] = Game.Shell.RoomFor(slot.Definition.Id);
                if (!selected && !slot.Definition.IsFixed)
                {
                    _floor = i;
                    selected = true;
                }
                Floors[i].Label.text = Fa(FloorNumber(i).ToString());
                _outlines[i] = CreateOutline("Room", Theme.RoomOutline);
                if (Game.Shelter.Slots[i].Definition.HasBalcony)
                {
                    var balcony = CreateOutline("Balcony", Theme.BalconyOutline);
                    var surface = balcony.gameObject.AddComponent<Image>();
                    surface.color = Color.clear;
                    var button = balcony.gameObject.AddComponent<Button>();
                    button.targetGraphic = surface;
                    button.transition = Selectable.Transition.None;
                    button.navigation = new Navigation { mode = Navigation.Mode.None };
                    button.onClick.AddListener(() => SelectBalcony(index));
                    _balconies[i] = balcony;
                }
                Floors[i].Button.onClick.AddListener(() => SelectFloor(index));
            }
            var tint = Selection.gameObject.AddComponent<Image>();
            tint.color = Theme.SelectedRoomFill;
            tint.raycastTarget = false;
        }

        private RectTransform CreateOutline(string label, Color color)
        {
            // Draw behind the floor badges so the vertical line never crosses a number.
            var border = Instantiate(Selection, Selection.parent);
            border.SetAsFirstSibling();
            border.name = label + " outline";
            foreach (var edge in border.GetComponentsInChildren<Image>())
            {
                edge.color = color;
                edge.raycastTarget = false;
            }
            return border;
        }

        private void LateUpdate()
        {
            if (!Game || !Markers.activeSelf) return;
            var canvasSize = ((RectTransform)Markers.transform).rect.size;
            for (int i = 0; i < Floors.Length; i++)
            {
                var room = RoomBounds(i);
                Vector2 min = World.WorldToViewportPoint(room.min);
                Vector2 max = World.WorldToViewportPoint(room.max);
                Vector2 center = (min + max) * .5f;

                // The hit area starts at the badge center and forwards taps to its button.
                var badge = (RectTransform)Floors[i].Button.transform;
                var anchor = new Vector2(min.x, center.y);
                if (badge.anchorMin != anchor) badge.anchorMin = badge.anchorMax = anchor;
                var size = Vector2.Scale(max - min, canvasSize);
                if (RoomTargets[i].sizeDelta != size) RoomTargets[i].sizeDelta = size;
                var sign = RoomSigns[i].rectTransform;
                if (sign.anchorMin != center) sign.anchorMin = sign.anchorMax = center;
                Fit(_outlines[i], min, max);
                if (_balconies[i])
                    Fit(_balconies[i], new Vector2(max.x, min.y), World.WorldToViewportPoint(BalconyBounds(i).max));
                if (i == _floor)
                {
                    var selected = _page == Page.Balcony ? _balconies[i] : _outlines[i];
                    Fit(Selection, selected.anchorMin, selected.anchorMax);
                }
            }
        }

        private static void Fit(RectTransform target, Vector2 min, Vector2 max)
        {
            if (target.anchorMin != min) target.anchorMin = min;
            if (target.anchorMax != max) target.anchorMax = max;
        }
    }
}
