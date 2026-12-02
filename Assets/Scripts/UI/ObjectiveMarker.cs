using Ecos.Core;
using Ecos.Data;
using Ecos.World;
using TMPro;
using UnityEngine;

namespace Ecos.UI
{
    /// <summary>
    /// Guía hacia el objetivo actual: una flecha flotante sobre el destino y, si está fuera de
    /// pantalla, una flecha en el borde que apunta hacia él con la distancia en metros.
    /// </summary>
    public class ObjectiveMarker : MonoBehaviour
    {
        [SerializeField] private GameChannels channels;
        [SerializeField] private Sprite worldMarkerSprite;
        [SerializeField] private RectTransform edgeArrow;
        [SerializeField] private TMP_Text edgeDistance;
        [SerializeField] private float edgeMargin = 70f;

        private SpriteRenderer worldMarker;
        private ObjectiveTarget target;
        private Transform player;
        private RectTransform canvasRect;
        private float retryAt;

        private void Awake()
        {
            var go = new GameObject("[MarcadorObjetivo]");
            worldMarker = go.AddComponent<SpriteRenderer>();
            worldMarker.sprite = worldMarkerSprite;
            worldMarker.sortingOrder = 200;
            go.transform.localScale = Vector3.one * 1.8f;   // bien visible a distancia
            worldMarker.enabled = false;
            canvasRect = (RectTransform)GetComponentInParent<Canvas>().transform;
            edgeArrow.gameObject.SetActive(false);
        }

        private void OnEnable() => channels.quests.OnChanged += Retarget;
        private void OnDisable() => channels.quests.OnChanged -= Retarget;

        private void OnDestroy()
        {
            if (worldMarker != null) Destroy(worldMarker.gameObject);
        }

        private void Retarget()
        {
            var active = channels.quests.Active;
            target = active.Count > 0 ? ObjectiveTarget.Find(active[^1].targetId) : null;
        }

        private int shownMeters = -1;

        private void LateUpdate()
        {
            if (target == null && Time.unscaledTime >= retryAt)
            {
                retryAt = Time.unscaledTime + 0.5f;
                Retarget();
            }
            if (player == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) player = p.transform;
            }

            Camera cam = Camera.main;
            bool show = target != null && cam != null && !GameplayLock.IsLocked;
            worldMarker.enabled = show;
            if (!show)
            {
                edgeArrow.gameObject.SetActive(false);
                return;
            }

            // Flecha flotante que sube y baja sobre el destino.
            Vector3 pos = target.MarkerPosition + Vector3.up * (Mathf.Sin(Time.time * 4f) * 0.15f);
            worldMarker.transform.position = pos;

            Vector3 vp = cam.WorldToViewportPoint(pos);
            bool onScreen = vp.z > 0f && vp.x > 0.03f && vp.x < 0.97f && vp.y > 0.05f && vp.y < 0.95f;
            edgeArrow.gameObject.SetActive(!onScreen);
            if (onScreen) return;

            // Flecha en el borde de la pantalla apuntando al destino.
            Vector2 size = canvasRect.rect.size;
            Vector2 center = size * 0.5f;
            Vector2 dir = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
            dir.Normalize();
            Vector2 half = center - Vector2.one * edgeMargin;
            float scale = Mathf.Min(half.x / Mathf.Max(0.001f, Mathf.Abs(dir.x)), half.y / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
            edgeArrow.anchoredPosition = dir * scale;
            edgeArrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            if (edgeDistance != null && player != null)
            {
                // Optimización (GC): solo se arma un texto nuevo cuando cambian los metros enteros,
                // no en cada cuadro mientras el objetivo está fuera de la pantalla.
                int meters = Mathf.RoundToInt(Vector2.Distance(player.position, target.transform.position));
                if (meters != shownMeters)
                {
                    shownMeters = meters;
                    edgeDistance.text = $"{meters} m";
                }
                edgeDistance.rectTransform.rotation = Quaternion.identity;
            }
        }
    }
}
