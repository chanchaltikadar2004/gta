using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GtaCity
{
    /// <summary>
    /// GTA-style bottom-left top-down Minimap using an Orthographic RenderTexture camera
    /// plus dynamic blips for Player, Mission Waypoint, and nearby Police/Enemies.
    /// </summary>
    public class MinimapController : MonoBehaviour
    {
        private Camera _minimapCam;
        private RenderTexture _rt;
        private RectTransform _mapRect;
        private RectTransform _playerArrow;
        private RectTransform _objectiveBlip;
        private readonly List<RectTransform> _blipPool = new List<RectTransform>();

        private float _orthoSize = 42f;

        public void Initialize(RectTransform containerRect)
        {
            _mapRect = containerRect;

            _rt = new RenderTexture(256, 256, 16);
            _rt.name = "MinimapRT";

            var camGo = new GameObject("MinimapCamera");
            _minimapCam = camGo.AddComponent<Camera>();
            _minimapCam.orthographic = true;
            _minimapCam.orthographicSize = _orthoSize;
            _minimapCam.clearFlags = CameraClearFlags.SolidColor;
            _minimapCam.backgroundColor = new Color(0.12f, 0.14f, 0.17f);
            _minimapCam.targetTexture = _rt;
            _minimapCam.cullingMask = ~0;
            _minimapCam.depth = -5;

            var rawImg = containerRect.GetComponent<RawImage>();
            if (rawImg != null)
                rawImg.texture = _rt;

            // Player indicator at center
            var arrowImg = GameUtils.CreateUIImage(containerRect, "PlayerBlip", new Color(0.2f, 0.95f, 0.45f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 14f));
            _playerArrow = arrowImg.rectTransform;

            // Objective indicator
            var objImg = GameUtils.CreateUIImage(containerRect, "ObjectiveBlip", new Color(1f, 0.85f, 0.15f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f));
            _objectiveBlip = objImg.rectTransform;
            _objectiveBlip.gameObject.SetActive(false);

            // Pool of NPC/Police blips
            for (int i = 0; i < 16; i++)
            {
                var b = GameUtils.CreateUIImage(containerRect, $"NpcBlip_{i}", Color.red,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7f, 7f));
                b.gameObject.SetActive(false);
                _blipPool.Add(b.rectTransform);
            }
        }

        private void LateUpdate()
        {
            var player = PlayerController.Instance;
            if (player == null || _minimapCam == null || _mapRect == null) return;

            Transform focus = player.IsInVehicle ? player.CurrentVehicle.transform : player.transform;
            float targetOrtho = player.IsInVehicle ? 58f : 40f;
            _orthoSize = Mathf.Lerp(_orthoSize, targetOrtho, Time.deltaTime * 4f);
            _minimapCam.orthographicSize = _orthoSize;

            _minimapCam.transform.position = new Vector3(focus.position.x, 85f, focus.position.z);
            _minimapCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            if (_playerArrow != null)
                _playerArrow.localRotation = Quaternion.Euler(0f, 0f, -focus.eulerAngles.y);

            float halfMapPx = _mapRect.rect.width * 0.5f;

            // Update Objective Blip
            var mm = MissionManager.Instance;
            if (mm != null && mm.HasObjective && _objectiveBlip != null)
            {
                _objectiveBlip.gameObject.SetActive(true);
                Vector2 uiPos = WorldToMapPos(mm.ObjectivePosition, focus.position, halfMapPx, true);
                _objectiveBlip.anchoredPosition = uiPos;
                float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.2f;
                _objectiveBlip.localScale = new Vector3(pulse, pulse, 1f);
            }
            else if (_objectiveBlip != null)
            {
                _objectiveBlip.gameObject.SetActive(false);
            }

            // Update Police & Enemy Blips
            int used = 0;
            var npcs = NpcAI.AllNpcs;
            for (int i = 0; i < npcs.Count && used < _blipPool.Count; i++)
            {
                var npc = npcs[i];
                if (npc == null || npc.IsDead) continue;
                if (npc.Role != CharacterRole.Police && !npc.IsMissionEnemy) continue;

                Vector2 p = WorldToMapPos(npc.transform.position, focus.position, halfMapPx, false);
                if (Mathf.Abs(p.x) > halfMapPx || Mathf.Abs(p.y) > halfMapPx) continue;

                var blip = _blipPool[used++];
                blip.gameObject.SetActive(true);
                blip.anchoredPosition = p;
                var img = blip.GetComponent<Image>();
                if (img != null)
                {
                    if (npc.Role == CharacterRole.Police)
                        img.color = (Mathf.Sin(Time.time * 10f) > 0f) ? new Color(1f, 0.2f, 0.2f) : new Color(0.25f, 0.55f, 1f);
                    else
                        img.color = new Color(1f, 0.35f, 0.1f);
                }
            }

            for (int i = used; i < _blipPool.Count; i++)
                _blipPool[i].gameObject.SetActive(false);
        }

        private Vector2 WorldToMapPos(Vector3 worldPos, Vector3 centerPos, float halfMapPx, bool clampToEdge)
        {
            Vector3 delta = worldPos - centerPos;
            float nx = delta.x / _orthoSize;
            float ny = delta.z / _orthoSize;
            Vector2 pos = new Vector2(nx * halfMapPx, ny * halfMapPx);
            if (clampToEdge)
            {
                pos.x = Mathf.Clamp(pos.x, -halfMapPx + 8f, halfMapPx - 8f);
                pos.y = Mathf.Clamp(pos.y, -halfMapPx + 8f, halfMapPx - 8f);
            }
            return pos;
        }

        private void OnDestroy()
        {
            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
            }
        }
    }
}
