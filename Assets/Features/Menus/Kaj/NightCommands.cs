using Survive.Waves;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Survive.Menus
{
    [RequireComponent(typeof(KajDesk))]
    public sealed class NightCommands : MonoBehaviour, IPointerClickHandler
    {
        private KajDesk _desk;
        private FirstWaveController _game;
        private NightOverlay _overlay;
        private int _selected = -1;
        private float _blend;
        private bool _placing;
        private float _aimX;
        private bool _ownsClock;
        private Button _cancel;
        public int SelectedFloor => _selected;
        public bool Placing => _placing;
        private bool Active => _game && _game.State == WaveState.Active;

        private void Awake()
        {
            _desk = GetComponent<KajDesk>();
            _game = _desk.Game;
            _overlay = new NightOverlay(_game, _desk.Theme);
            // The street catches taps behind the HUD, so a UI press cannot issue a world order.
            var street = new GameObject("Street input", typeof(RectTransform), typeof(Image));
            var area = (RectTransform)street.transform;
            area.SetParent(_desk.Battle.transform, false);
            area.SetAsFirstSibling();
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = area.offsetMax = Vector2.zero;
            street.GetComponent<Image>().color = Color.clear;
            var button = _desk.Spotlight.Button;
            button.onClick.AddListener(ToggleSpotlight);
            button.gameObject.AddComponent<SpotlightDrag>().Commands = this;
            _desk.Repair.Button.onClick.AddListener(Cancel);
            _cancel = Instantiate(_desk.Return.Button, _desk.Battle.transform, false);
            _cancel.name = "Cancel command";
            var rect = (RectTransform)_cancel.transform;
            rect.anchorMin = new Vector2(.77f, .45f);
            rect.anchorMax = new Vector2(.98f, .56f);
            var frame = Instantiate(_desk.Spotlight.Plate, rect, false);
            frame.transform.SetAsFirstSibling();
            var theme = _desk.Theme;
            frame.Style(theme.Tile, theme.Ink, theme.Rim, theme.Corner, theme.Border);
            _cancel.image.color = Color.clear;
            _cancel.targetGraphic = frame;
            _cancel.GetComponentInChildren<TMPro.TMP_Text>(true).text = KajDesk.Fa("انصراف");
            _cancel.onClick.AddListener(Cancel);
            _cancel.gameObject.SetActive(false);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && Active)
                Tap(_desk.World.ScreenToWorldPoint(e.position));
        }

        public void Tap(Vector2 world)
        {
            if (!Active) return;
            if (_placing)
            {
                if (InLane(world)) _game.TrySpotlight(world.x);
                Cancel();
                return;
            }
            var combat = _game.Combat;
            if (_selected >= 0)
            {
                int enemy = combat.EnemyAt(world);
                if (enemy >= 0)
                {
                    if (combat.TryLock(_selected, enemy)) Cancel();
                    return;
                }
            }

            for (int i = 0; i < combat.Posts.Count; i++)
            {
                var view = _game.Shell.RoomFor(combat.Posts[i].SlotId);
                var room = view.WorldBounds;
                Vector2 feet = view.PostAnchor.position;
                if (!room.Contains(world) &&
                    (Mathf.Abs(world.x - feet.x) > .85f || world.y < feet.y || world.y > feet.y + 1.4f))
                    continue;

                if (_selected >= 0)
                {
                    if (i == _selected) combat.ClearLock(i);
                    else if (!combat.TryMove(_selected, i)) return;
                    Cancel();
                }
                else if (combat.CanSelect(i))
                {
                    _selected = i;
                    _blend = 0;
                    _ownsClock = true;
                }
                return;
            }
            Cancel();
        }

        private void ToggleSpotlight()
        {
            bool placing = _placing;
            Cancel();
            if (placing || !Active || !_game.CanSpotlight) return;
            _placing = true;
            _desk.ShowSpotlightAim(true);
            _aimX = _game.Combat.AttackSlots[0].position.x + _game.SpotlightRadius;
        }

        private bool InLane(Vector2 p)
        {
            var stop = _game.Combat.AttackSlots[0].position;
            return p.x >= stop.x - .3f && p.y >= stop.y - .75f && p.y <= stop.y + 1.75f &&
                p.x <= _desk.World.ViewportToWorldPoint(Vector3.right).x;
        }

        internal void Drag(Vector2 screen, bool release)
        {
            if (!_placing) return;
            Vector2 point = _desk.World.ScreenToWorldPoint(screen);
            if (release)
            {
                if (Active && InLane(point)) _game.TrySpotlight(point.x);
                Cancel();
            }
            else _aimX = Mathf.Max(_game.Combat.AttackSlots[0].position.x, point.x);
        }

        internal void StartDrag()
        {
            if (!_placing) ToggleSpotlight();
        }

        private void LateUpdate()
        {
            if (!Active || Input.GetKeyDown(KeyCode.Escape) ||
                (_selected >= 0 && !_game.Combat.CanSelect(_selected)))
            {
                Cancel();
                return;
            }
            if (_ownsClock)
            {
                _blend = Mathf.Min(1, _blend + Time.unscaledDeltaTime / .14f);
                Time.timeScale = Mathf.SmoothStep(1, .4f, _blend);
            }
            bool showCancel = _selected >= 0 || _placing;
            if (_cancel.gameObject.activeSelf != showCancel) _cancel.gameObject.SetActive(showCancel);
            _overlay.Draw(_selected, _placing, _aimX);
        }

        public void Cancel()
        {
            if (_cancel && _cancel.gameObject.activeSelf) _cancel.gameObject.SetActive(false);
            if (_ownsClock) Time.timeScale = 1f;
            _ownsClock = false;
            _selected = -1;
            if (_placing && _desk) _desk.ShowSpotlightAim(false);
            _placing = false;
            _overlay?.ClearCommands();
        }

        private void OnApplicationPause(bool paused) { if (paused) Cancel(); }
        private void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
        private void OnDisable() => Cancel();
        private void OnDestroy()
        {
            Cancel();
            _overlay?.Dispose();
        }
    }
}
