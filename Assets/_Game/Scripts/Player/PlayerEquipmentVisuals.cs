using Houkimajo.Progression;
using UnityEngine;

namespace Houkimajo.Player
{
    /// <summary>Hiện vòng tinh thể và tinh linh trên các object con tách khỏi hitbox.</summary>
    [DisallowMultipleComponent]
    public class PlayerEquipmentVisuals : MonoBehaviour
    {
        [SerializeField, Tooltip("Tâm vòng tinh thể tính từ tâm nhân vật.")]
        private Vector2 crystalOffset = new Vector2(0f, -0.3f);
        [SerializeField, Tooltip("Vị trí tinh linh cố bay theo, tính từ tâm nhân vật.")]
        private Vector2 petOffset = new Vector2(-0.70f, 0.35f);
        [SerializeField, Min(0.01f), Tooltip("Độ trễ của tinh linh khi bám theo nhân vật.")]
        private float followSeconds = 0.22f;

        private EquipmentSO crystal;
        private EquipmentSO pet;
        private GameObject crystalVisual;
        private GameObject petVisual;
        private SpriteRenderer playerRenderer;
        private SpriteRenderer[] rings;
        private Color[] ringColors;
        private Vector3 petPosition;
        private Vector3 petVelocity;

        private void Awake()
        {
            var flight = GetComponentInChildren<PlayerFlightAnimation>();
            playerRenderer = flight != null ? flight.GetComponent<SpriteRenderer>() : GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            ProgressionService.EquipmentChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            ProgressionService.EquipmentChanged -= Refresh;
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f)
                return;

            if (petVisual != null)
            {
                var target = transform.position + (Vector3)petOffset;
                target.y += Mathf.Sin(Time.time * 2.8f) * 0.07f;
                petPosition = Vector3.SmoothDamp(petPosition, target, ref petVelocity, followSeconds);
                petVisual.transform.position = petPosition;
            }

            if (crystalVisual == null)
                return;
            if (crystal.Rarity == EquipmentRarity.SR)
            {
                for (int i = 0; i < rings.Length; i++)
                    rings[i].transform.Rotate(0f, 0f, (i % 2 == 0 ? 22f : -16f) * Time.deltaTime);
            }
            else if (crystal.Rarity == EquipmentRarity.SSS)
            {
                crystalVisual.transform.Rotate(0f, 0f, 9f * Time.deltaTime);
                float glow = Mathf.Lerp(0.72f, 1f, 0.5f + Mathf.Sin(Time.time * 2f) * 0.5f);
                for (int i = 0; i < rings.Length; i++)
                {
                    Color color = ringColors[i];
                    color.a *= glow;
                    rings[i].color = color;
                }
            }
        }

        private void Refresh()
        {
            var nextCrystal = ProgressionService.GetEquipped(EquipmentSlot.Crystal);
            if (nextCrystal != crystal)
            {
                crystal = nextCrystal;
                crystalVisual = ReplaceVisual(crystalVisual, crystal, crystalOffset, -2, out rings);
                ringColors = new Color[rings.Length];
                for (int i = 0; i < rings.Length; i++)
                    ringColors[i] = rings[i].color;
            }

            var nextPet = ProgressionService.GetEquipped(EquipmentSlot.Pet);
            if (nextPet != pet)
            {
                pet = nextPet;
                petVisual = ReplaceVisual(petVisual, pet, petOffset, 1, out _);
                petPosition = transform.position + (Vector3)petOffset;
                petVelocity = Vector3.zero;
            }
        }

        private GameObject ReplaceVisual(GameObject previous, EquipmentSO item, Vector2 offset, int order,
            out SpriteRenderer[] renderers)
        {
            if (previous != null)
            {
                previous.SetActive(false);
                Destroy(previous);
            }

            if (item == null || item.VisualPrefab == null)
            {
                renderers = System.Array.Empty<SpriteRenderer>();
                return null;
            }

            var visual = Instantiate(item.VisualPrefab, transform);
            visual.transform.localPosition = offset;
            renderers = visual.GetComponentsInChildren<SpriteRenderer>(true);
            if (playerRenderer != null)
            {
                foreach (var renderer in renderers)
                {
                    renderer.sortingLayerID = playerRenderer.sortingLayerID;
                    renderer.sortingOrder = playerRenderer.sortingOrder + order;
                }
            }
            return visual;
        }
    }
}
