using System;
using System.Collections.Generic;
using ThungLungVanMoc.CombatFeel;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Sprites;

namespace ThungLungVanMoc.Systems
{
    /// <summary>
    /// Creates pixel-crisp, SpriteMask-clipped upside-down water reflections for nearby shoreline
    /// environment sprites (trees, Wizard Tower, lanterns, wisps, pier pilings) and dynamically
    /// mirrors Player_Aren and nearby NPCs in LateUpdate() with exact foot-to-waterline alignment.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class LakeWaterReflector : MonoBehaviour
    {
        [Serializable]
        public struct StaticReflectionBinding
        {
            public SpriteRenderer sourceRenderer;
            public SpriteRenderer reflectionRenderer;
            public Transform baselineRoot;
            public float opacityMultiplier;
            public float waterlineOffset;
        }

        [Header("Lake Reflection Zone")]
        [SerializeField] private Vector2 lakeHalfExtents = new Vector2(5.2f, 3.3f);
        [SerializeField] private float northMargin = 4.6f;
        [SerializeField] private float sideMargin = 2.6f;
        [SerializeField] private float southMargin = 1.2f;

        [Header("Reflection Rendering")]
        [SerializeField] private Material reflectionMaterial;
        [SerializeField] private string reflectionSortingLayer = "Water";
        [SerializeField] private int reflectionSortingOrder = 3;
        [Range(0.55f, 1.0f)]
        [SerializeField] private float verticalSquash = 0.84f;
        [Range(0.2f, 1.0f)]
        [SerializeField] private float defaultOpacity = 0.92f;
        [Range(0f, 1f)]
        [SerializeField] private float nightAmount = 0f;

        [SerializeField] private List<StaticReflectionBinding> staticBindings = new List<StaticReflectionBinding>();

        private struct DynamicBinding
        {
            public Transform actorRoot;
            public ArenChibiVisuals arenVisuals;
            public SpriteRenderer fixedSourceSR;
            public SpriteRenderer reflectionSR;
            public float waterlineOffset;
        }

        private readonly List<DynamicBinding> _dynamicBindings = new List<DynamicBinding>();
        private Transform _dynamicContainer;
        private MaterialPropertyBlock _mpb;
        private bool _dynamicScanned;

        private static readonly int SpriteUVRectId = Shader.PropertyToID("_SpriteUVRect");
        private static readonly int ReflectionAlphaId = Shader.PropertyToID("_ReflectionAlpha");
        private static readonly int NightAmountId = Shader.PropertyToID("_NightAmount");

        public int StaticReflectionCount => staticBindings != null ? staticBindings.Count : 0;

        public void Configure(
            Material mat,
            Vector2 halfExtents,
            string sortingLayer = "Water",
            int sortingOrder = 3,
            float squash = 0.84f)
        {
            reflectionMaterial = mat;
            lakeHalfExtents = halfExtents;
            reflectionSortingLayer = sortingLayer;
            reflectionSortingOrder = sortingOrder;
            verticalSquash = squash;
        }

        public void SetNightAmount(float value)
        {
            nightAmount = Mathf.Clamp01(value);
            ApplyNightToAllStatic();
        }

        private void OnEnable()
        {
            _dynamicScanned = false;
            ApplyNightToAllStatic();
        }

        private void OnDisable()
        {
            CleanupDynamicContainer();
        }

        /// <summary>
        /// Scans nearby shoreline environment props &amp; buildings (excluding shadows, tilemaps, crops,
        /// water sprites, and dynamic actors) and builds SpriteMask-clipped static reflection renderers.
        /// Called by BuildMap1AEditor after ApplyExactYSortAnchors &amp; shadow attachment.
        /// </summary>
        public int RebuildStaticReflections()
        {
            staticBindings.Clear();
            Transform container = transform.Find("_StaticReflections");
            if (container != null)
            {
                if (Application.isPlaying) Destroy(container.gameObject);
                else DestroyImmediate(container.gameObject);
            }

            if (reflectionMaterial == null) return 0;

            GameObject containerGo = new GameObject("_StaticReflections");
            containerGo.transform.SetParent(transform, false);
            container = containerGo.transform;

            Vector3 lakePos = transform.position;
            float minX = lakePos.x - lakeHalfExtents.x - sideMargin;
            float maxX = lakePos.x + lakeHalfExtents.x + sideMargin;
            float minY = lakePos.y - lakeHalfExtents.y - southMargin;
            float maxY = lakePos.y + lakeHalfExtents.y + northMargin;

            SpriteRenderer[] allSrs = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allSrs.Length; i++)
            {
                SpriteRenderer src = allSrs[i];
                if (!ShouldReflectStatic(src, out Transform baseRoot, out float opacityMul, out float wlOffset))
                    continue;

                Vector3 bp = baseRoot.position;
                if (bp.x < minX || bp.x > maxX || bp.y < minY || bp.y > maxY)
                    continue;

                GameObject reflGo = new GameObject($"Refl_{baseRoot.name}");
                reflGo.transform.SetParent(container, false);

                SpriteRenderer reflSr = reflGo.AddComponent<SpriteRenderer>();
                reflSr.sharedMaterial = reflectionMaterial;
                reflSr.sortingLayerName = reflectionSortingLayer;
                reflSr.sortingOrder = reflectionSortingOrder;
                reflSr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

                var binding = new StaticReflectionBinding
                {
                    sourceRenderer = src,
                    reflectionRenderer = reflSr,
                    baselineRoot = baseRoot,
                    opacityMultiplier = opacityMul,
                    waterlineOffset = wlOffset
                };

                SyncSingleReflection(src, reflSr, baseRoot.position.y, opacityMul, wlOffset);
                staticBindings.Add(binding);
            }

            return staticBindings.Count;
        }

        private bool ShouldReflectStatic(SpriteRenderer src, out Transform baseRoot, out float opacityMul, out float waterlineOffset)
        {
            baseRoot = null;
            opacityMul = defaultOpacity;
            waterlineOffset = 0.02f;

            if (src == null || src.sprite == null) return false;
            if (src.transform.IsChildOf(transform)) return false;

            string goName = src.gameObject.name;
            if (goName.StartsWith("_CastShadow", StringComparison.Ordinal)) return false;
            if (goName.StartsWith("Refl_", StringComparison.Ordinal)) return false;
            if (goName.StartsWith("Halo_", StringComparison.Ordinal)) return false;

            string spName = src.sprite.name;
            if (spName.StartsWith("spirit_lake_", StringComparison.OrdinalIgnoreCase) ||
                spName.StartsWith("lake_", StringComparison.OrdinalIgnoreCase) ||
                spName.StartsWith("fish_", StringComparison.OrdinalIgnoreCase) ||
                spName.StartsWith("crops_", StringComparison.OrdinalIgnoreCase) ||
                spName.StartsWith("fx_", StringComparison.OrdinalIgnoreCase) ||
                spName.StartsWith("shadow_", StringComparison.OrdinalIgnoreCase) ||
                spName.StartsWith("void_fog_", StringComparison.OrdinalIgnoreCase))
                return false;

            baseRoot = (goName == "_Visual" && src.transform.parent != null) ? src.transform.parent : src.transform;

            // Skip dynamic actors (handled live in LateUpdate)
            if (baseRoot.name == "Player_Aren" || baseRoot.root.name == "Player_Aren") return false;
            if (baseRoot.name.StartsWith("NPC_", StringComparison.Ordinal)) return false;

            // Allow Wooden Pier (Props_Low) so its pilings reflect into the water directly below!
            if (spName.StartsWith("wood_pier_dock_", StringComparison.OrdinalIgnoreCase))
            {
                opacityMul = 0.72f;
                waterlineOffset = -0.10f;
                return true;
            }

            // Only reflect Y_Sorted shoreline assets (trees, Wizard Tower, bushes, rocks, lamps, wisps)
            if (!string.Equals(src.sortingLayerName, "Y_Sorted", StringComparison.Ordinal))
                return false;

            if (spName.StartsWith("wisp_", StringComparison.OrdinalIgnoreCase))
            {
                opacityMul = 0.95f;
                waterlineOffset = 0.35f;
            }
            else if (spName.StartsWith("wizard_tower_", StringComparison.OrdinalIgnoreCase))
            {
                opacityMul = 0.96f;
                waterlineOffset = 0.04f;
            }
            else if (spName.StartsWith("tree_", StringComparison.OrdinalIgnoreCase))
            {
                opacityMul = 0.94f;
                waterlineOffset = 0.02f;
            }
            else
            {
                opacityMul = 0.80f;
                waterlineOffset = 0.02f;
            }

            return true;
        }

        private void LateUpdate()
        {
            if (reflectionMaterial == null) return;

            // Keep wisps/moving static bindings synced if needed
            if (Application.isPlaying)
            {
                if (!_dynamicScanned)
                    ScanDynamicActors();

                UpdateDynamicActorReflections();
            }
        }

        private void ScanDynamicActors()
        {
            _dynamicScanned = true;
            CleanupDynamicContainer();

            GameObject dynGo = new GameObject("_DynamicReflections");
            dynGo.transform.SetParent(transform, false);
            _dynamicContainer = dynGo.transform;

            // 1. Track Player_Aren (live smooth sheet OR legacy body)
            GameObject aren = GameObject.Find("Player_Aren");
            if (aren != null)
            {
                ArenChibiVisuals visuals = aren.GetComponent<ArenChibiVisuals>();
                SpriteRenderer fallbackSr = FindBestFallbackRenderer(aren.transform);
                if (visuals != null || fallbackSr != null)
                {
                    SpriteRenderer reflSr = CreateDynamicReflectionRenderer("Refl_Player_Aren");
                    _dynamicBindings.Add(new DynamicBinding
                    {
                        actorRoot = aren.transform,
                        arenVisuals = visuals,
                        fixedSourceSR = fallbackSr,
                        reflectionSR = reflSr,
                        waterlineOffset = 0.08f
                    });
                }
            }

            // 2. Track any nearby NPCs (e.g. Alchemist if near the east shore)
            GameObject npcsGroup = GameObject.Find("NPCs_And_Interactables");
            if (npcsGroup != null)
            {
                foreach (Transform child in npcsGroup.transform)
                {
                    if (!child.name.StartsWith("NPC_", StringComparison.Ordinal)) continue;
                    Transform vis = child.Find("_Visual");
                    SpriteRenderer sr = vis != null ? vis.GetComponent<SpriteRenderer>() : child.GetComponent<SpriteRenderer>();
                    if (sr == null) continue;
                    // Only track NPCs within 10u of lake center
                    if (Vector2.Distance(child.position, transform.position) > 12f) continue;

                    SpriteRenderer reflSr = CreateDynamicReflectionRenderer($"Refl_{child.name}");
                    _dynamicBindings.Add(new DynamicBinding
                    {
                        actorRoot = child,
                        arenVisuals = null,
                        fixedSourceSR = sr,
                        reflectionSR = reflSr,
                        waterlineOffset = 0.04f
                    });
                }
            }
        }

        private SpriteRenderer CreateDynamicReflectionRenderer(string objName)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(_dynamicContainer, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = reflectionMaterial;
            sr.sortingLayerName = reflectionSortingLayer;
            sr.sortingOrder = reflectionSortingOrder;
            sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            sr.enabled = false;
            return sr;
        }

        private static SpriteRenderer FindBestFallbackRenderer(Transform root)
        {
            SpriteRenderer[] srs = root.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < srs.Length; i++)
            {
                if (srs[i] == null) continue;
                string n = srs[i].gameObject.name;
                if (n.Contains("Shadow") || n == "Weapon" || n == "SlashFX" || n == "Hat") continue;
                if (srs[i].sprite != null) return srs[i];
            }
            return null;
        }

        private void UpdateDynamicActorReflections()
        {
            Vector3 lakePos = transform.position;
            float rx = lakeHalfExtents.x + sideMargin + 1.5f;
            float ryN = lakeHalfExtents.y + northMargin;
            float ryS = lakeHalfExtents.y + southMargin + 1.0f;

            for (int i = 0; i < _dynamicBindings.Count; i++)
            {
                DynamicBinding b = _dynamicBindings[i];
                if (b.actorRoot == null || b.reflectionSR == null) continue;

                SpriteRenderer src = null;
                if (b.arenVisuals != null && b.arenVisuals.IsSmoothActive && b.arenVisuals.smoothBodySR != null)
                    src = b.arenVisuals.smoothBodySR;
                else
                    src = b.fixedSourceSR;

                if (src == null || src.sprite == null || !src.enabled || !src.gameObject.activeInHierarchy)
                {
                    b.reflectionSR.enabled = false;
                    continue;
                }

                Vector3 ap = b.actorRoot.position;
                if (Mathf.Abs(ap.x - lakePos.x) > rx || ap.y > lakePos.y + ryN || ap.y < lakePos.y - ryS)
                {
                    b.reflectionSR.enabled = false;
                    continue;
                }

                b.reflectionSR.enabled = true;
                // Drop reflection below elevated wooden pier deck (X in -21.0..-19.0, Y in 3.6..5.2) so Aren's reflection shimmers cleanly in open water beneath the pier!
                bool onPier = (ap.x >= -21.0f && ap.x <= -19.0f && ap.y >= 3.6f && ap.y <= 5.2f);
                float wlOffset = onPier ? 0.34f : b.waterlineOffset;
                SyncSingleReflection(src, b.reflectionSR, ap.y, 1.0f, wlOffset);
            }
        }

        private void ApplyNightToAllStatic()
        {
            if (staticBindings == null) return;
            for (int i = 0; i < staticBindings.Count; i++)
            {
                StaticReflectionBinding b = staticBindings[i];
                if (b.sourceRenderer == null || b.reflectionRenderer == null || b.baselineRoot == null) continue;
                SyncSingleReflection(b.sourceRenderer, b.reflectionRenderer, b.baselineRoot.position.y, b.opacityMultiplier, b.waterlineOffset);
            }
        }

        private void SyncSingleReflection(
            SpriteRenderer src,
            SpriteRenderer refl,
            float baselineY,
            float opacityMul,
            float waterlineOffset)
        {
            if (src == null || refl == null || src.sprite == null) return;

            refl.sprite = src.sprite;
            refl.flipX = src.flipX;
            refl.flipY = src.flipY;
            refl.color = src.color;
            refl.sharedMaterial = reflectionMaterial;
            refl.sortingLayerName = reflectionSortingLayer;
            refl.sortingOrder = reflectionSortingOrder;
            refl.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

            Vector3 srcPos = src.transform.position;
            Vector3 srcScale = src.transform.lossyScale;
            float reflY = (baselineY - waterlineOffset) - (srcPos.y - baselineY) * verticalSquash;

            refl.transform.position = new Vector3(srcPos.x, reflY, 0f);
            refl.transform.rotation = Quaternion.identity;

            // Convert desired world scale into localScale cleanly (parent is uniform 1,1,1)
            refl.transform.localScale = new Vector3(srcScale.x, -Mathf.Abs(srcScale.y) * verticalSquash, 1f);

            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            refl.GetPropertyBlock(_mpb);
            _mpb.SetVector(SpriteUVRectId, DataUtility.GetOuterUV(src.sprite));
            _mpb.SetFloat(ReflectionAlphaId, opacityMul);
            _mpb.SetFloat(NightAmountId, nightAmount);
            refl.SetPropertyBlock(_mpb);
        }

        private void CleanupDynamicContainer()
        {
            _dynamicBindings.Clear();
            if (_dynamicContainer != null)
            {
                if (Application.isPlaying) Destroy(_dynamicContainer.gameObject);
                else DestroyImmediate(_dynamicContainer.gameObject);
                _dynamicContainer = null;
            }
        }
    }
}
