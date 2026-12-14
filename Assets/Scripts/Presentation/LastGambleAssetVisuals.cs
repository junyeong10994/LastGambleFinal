using System.Collections.Generic;
using LastGamble.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastGamble.Presentation
{
    [DisallowMultipleComponent]
    public sealed class LastGambleAssetVisuals : MonoBehaviour
    {
        [SerializeField] private GameObject lighter = null;
        [SerializeField] private GameObject cigarettePack = null;
        [SerializeField] private GameObject stimulant = null;
        [SerializeField] private GameObject ammoToken = null;
        [SerializeField] private GameObject candle = null;
        [SerializeField] private GameObject candleFlame = null;
        [SerializeField] private GameObject revolver = null;

        private readonly List<ItemView> _items = new List<ItemView>();
        private readonly List<BulletView> _bullets = new List<BulletView>();
        private readonly List<CandleView> _candles = new List<CandleView>();
        private readonly Dictionary<Component, Swap> _swaps = new Dictionary<Component, Swap>();
        private readonly List<Component> _deleted = new List<Component>();
        private Transform _tableObjects;

        private sealed class Swap
        {
            public readonly List<GameObject> Visuals = new List<GameObject>();
            public readonly List<MeshRenderer> OriginalRenderers = new List<MeshRenderer>();
        }

        private void LateUpdate()
        {
            if (_tableObjects == null)
            {
                _tableObjects = transform.Find("TableObjects");
                if (_tableObjects == null)
                {
                    return;
                }

                ApplyRevolver(_tableObjects.GetComponentInChildren<RevolverView>(true));
            }

            foreach (Component view in _swaps.Keys)
            {
                if (view == null)
                {
                    _deleted.Add(view);
                }
            }

            foreach (Component view in _deleted)
            {
                _swaps.Remove(view);
            }

            _deleted.Clear();

            _tableObjects.GetComponentsInChildren(true, _items);
            foreach (ItemView item in _items)
            {
                GameObject visual = item.Item switch
                {
                    ItemType.Lighter => lighter,
                    ItemType.Cigarette => cigarettePack,
                    ItemType.Stimulant => stimulant,
                    _ => null,
                };
                ReplaceFlat(item, visual, false);
            }

            _tableObjects.GetComponentsInChildren(true, _bullets);
            foreach (BulletView bullet in _bullets)
            {
                ReplaceFlat(bullet, ammoToken, true);
            }

            _tableObjects.GetComponentsInChildren(true, _candles);
            foreach (CandleView view in _candles)
            {
                ApplyCandle(view);
            }
        }

        private void ReplaceFlat(Component view, GameObject visual, bool noShadow)
        {
            if (visual == null || _swaps.ContainsKey(view))
            {
                return;
            }

            Swap swap = BeginSwap(view);
            HideDirect(view.transform, swap);
            Spawn(visual, view.transform, swap, noShadow);
        }

        private void ApplyCandle(CandleView view)
        {
            if (_swaps.ContainsKey(view) || (candle == null && candleFlame == null))
            {
                return;
            }

            Swap swap = BeginSwap(view);
            Transform oldBody = view.transform.Find("Body");
            if (candle != null && oldBody != null)
            {
                Hide(oldBody, swap);
                Spawn(candle, view.transform, swap, false);
            }

            Transform oldFlame = view.transform.Find("Flame");
            if (candleFlame != null && oldFlame != null)
            {
                Hide(oldFlame, swap);
                Transform visual = Spawn(candleFlame, oldFlame, swap, true);
                visual.localScale = Vector3.Scale(visual.localScale, new Vector3(1f / 0.013f, 1f / 0.026f, 1f / 0.013f));
            }
        }

        private void ApplyRevolver(RevolverView view)
        {
            if (view == null || revolver == null || view.GetComponent<SigilSilverProp>() != null)
            {
                return;
            }

            Transform model = view.transform.Find("Model");
            Transform drum = model != null ? model.Find("Drum") : null;
            Transform hammer = model != null ? model.Find("Hammer") : null;
            if (drum == null || hammer == null || revolver.transform.Find("Drum") == null || revolver.transform.Find("Hammer") == null)
            {
                Debug.LogWarning("LastGambleAssetVisuals: 리볼버 모델 루트 바로 아래에 Drum, Hammer가 있어야 한다.", this);
                return;
            }

            Swap swap = BeginSwap(view);
            HideDirect(model, swap);
            HideDirect(drum, swap);
            HideDirect(hammer, swap);
            Transform shell = Spawn(revolver, model, swap, false);
            BindPivot(shell.Find("Drum"), drum, swap);
            BindPivot(shell.Find("Hammer"), hammer, swap);
        }

        private Swap BeginSwap(Component view)
        {
            var swap = new Swap();
            _swaps.Add(view, swap);
            return swap;
        }

        private static void BindPivot(Transform imported, Transform gamePivot, Swap swap)
        {
            Quaternion rotation = imported.localRotation;
            imported.SetParent(gamePivot, false);
            imported.SetLocalPositionAndRotation(Vector3.zero, rotation);
            swap.Visuals.Add(imported.gameObject);
        }

        private static Transform Spawn(GameObject visual, Transform parent, Swap swap, bool noShadow)
        {
            GameObject instance = Instantiate(visual, parent, false);
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (noShadow)
            {
                foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            swap.Visuals.Add(instance);
            return instance.transform;
        }

        private static void HideDirect(Transform root, Swap swap)
        {
            foreach (Transform child in root)
            {
                Hide(child, swap);
            }
        }

        private static void Hide(Transform node, Swap swap)
        {
            if (node.TryGetComponent(out MeshRenderer renderer) && renderer.enabled)
            {
                renderer.enabled = false;
                swap.OriginalRenderers.Add(renderer);
            }
        }

        private void OnDisable()
        {
            foreach (Swap swap in _swaps.Values)
            {
                foreach (GameObject visual in swap.Visuals)
                {
                    if (visual == null)
                    {
                        continue;
                    }

                    visual.SetActive(false);
                    Destroy(visual);
                }

                foreach (MeshRenderer renderer in swap.OriginalRenderers)
                {
                    if (renderer != null)
                    {
                        renderer.enabled = true;
                    }
                }
            }

            _swaps.Clear();
            _tableObjects = null;
        }
    }
}
