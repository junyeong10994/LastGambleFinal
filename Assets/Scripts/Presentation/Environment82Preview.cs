using System;
using System.Collections.Generic;
using System.Linq;
using LastGamble.Core;
using LastGamble.Data;
using LastGamble.Game;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastGamble.Presentation
{
    public sealed partial class Environment82Preview : MonoBehaviour
    {
        private const string Art = "Assets/LastGambleArt/Environment82/Prefabs/";
        private const string InteractiveKey = "LastGamble.Environment82.Interactive";

        private readonly List<GameObject> _added = new List<GameObject>();
        private readonly Dictionary<Renderer, bool> _old = new Dictionary<Renderer, bool>();
        private readonly Dictionary<CandleView, GameObject> _wax = new Dictionary<CandleView, GameObject>();
        private readonly List<Renderer> _rounds = new List<Renderer>();
        private GameFlowManager _flow;
        private OpponentView _opponent;
        private DealerView _dealer;
        private GameObject _harness;
        private GameObject _newDealer;
        private Light _spot;
        private Renderer _bulb;
        private Transform _drum;
        private Transform _hammer;
        private Transform _originalHammer;
        private Transform _prop;
        private MaterialPropertyBlock _emission;
        private int _nextCandleRefresh;
        private bool _applied;

        public GameObject Stage { get; private set; }
        public OpponentView Opponent => _opponent;
        public DealerView Dealer => _dealer;
        public Transform Prop => _prop;
        public bool Applied => _applied;
        public GameObject NewDealer => _newDealer;
        public Transform EnvironmentFill { get; private set; }


        internal static void ApplyDefault(GameFlowManager game, bool showDealer = true)
        {
            var assets = Resources.Load<SigilStageAssets>(SigilStageAssets.ResourceName);
            if (FindFirstObjectByType<Environment82Preview>() != null || assets == null
                || assets.Find("IndustrialChair") == null || assets.Find("Harness") == null)
                return;
            var room = game.gameObject.AddComponent<Environment82Preview>();
            room.Build(game, false, showDealer);
            room.SetPhase83(true);
            var table = game.MatchController.Table;
            var rig = room.NewDealer != null ? room.NewDealer.GetComponent<ReaperMotion>() : null;
            table.SigilDealer = SigilDealerDeal.Attach(rig, table.Layout.Deck,
                false);
        }

        public static Environment82Preview Attach(GameFlowManager game)
        {
            var component = game.gameObject.AddComponent<Environment82Preview>();
            component.Build(game, true);
            return component;
        }

        public static GameObject Asset(string name)
        {
            var catalog = Resources.Load<SigilStageAssets>(SigilStageAssets.ResourceName);
            var prefab = catalog != null ? catalog.Find(name) : null;
#if UNITY_EDITOR
            if (prefab == null)
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".prefab");
#endif
            return prefab != null ? prefab : throw new InvalidOperationException("Run Build environment prefabs. Missing " + name);
        }

        public static GameObject LegacyDealer(DealerView dealer) => dealer.Model;

        private GameObject Place(string name, Transform parent, Vector3 at, Quaternion rotation)
        {
            GameObject instance = Instantiate(Asset(name), parent);
            instance.name = name + "82";
            instance.transform.SetLocalPositionAndRotation(at, rotation);
            _added.Add(instance);
            return instance;
        }

        private void Hide(Renderer[] renderers, Func<Renderer, bool> filter = null)
        {
            foreach (Renderer skin in renderers)
            {
                if ((filter == null || filter(skin)) && _old.TryAdd(skin, skin.enabled))
                    skin.enabled = false;
            }
        }

        private void Build(GameFlowManager game, bool exhibitRounds, bool showDealer = true)
        {
            _flow = game;
            _opponent = FindFirstObjectByType<OpponentView>();
            _dealer = FindFirstObjectByType<DealerView>();
            Transform environment = GameObject.Find("Environment").transform;
            Stage = new GameObject("Phase 8.2 Basement");
            SceneManager.MoveGameObjectToScene(Stage, game.gameObject.scene);
            Transform stage = Stage.transform;
            Transform floor = environment.Find("Floor");
            Transform table = environment.Find("Table");
            Transform lamp = environment.Find("Lamp");
            Hide(floor.GetComponentsInChildren<Renderer>(true));
            Hide(table.GetComponentsInChildren<Renderer>(true));
            Hide(lamp.GetComponentsInChildren<Renderer>(true));
            Transform chair = _opponent.transform.Find("Chair");
            if (chair != null)
                Hide(chair.GetComponentsInChildren<Renderer>(true));
            Place("BasementRoom", stage, Vector3.zero, Quaternion.identity);
            Place("GamingTable", stage, table.position, table.rotation);
            Place("IndustrialChair", _opponent.transform, Vector3.zero, Quaternion.identity);
            Place("IndustrialChair", stage, new Vector3(0f,0f,-1.03f), Quaternion.identity);
            GameObject pendant = Place("PendantLamp", stage, lamp.position, lamp.rotation);
            _spot = lamp.GetComponentInChildren<Light>();
            _bulb = pendant.GetComponentsInChildren<Renderer>().Single(r => r.name == "BulbVisual");
            _emission = new MaterialPropertyBlock();
            EnvironmentFill = new GameObject("BasementFill82").transform;
            EnvironmentFill.SetParent(stage, false);
            MakeFill(EnvironmentFill, "RearWallWash", new Vector3(.10f,1.66f,4.38f), new Color(.82f,.69f,.55f), 2.1f,4.6f);
            MakeFill(EnvironmentFill, "LeftPipeBounce", new Vector3(-1.40f,1.86f,2.30f), new Color(.72f,.63f,.54f), 1.35f,3.6f);
            MakeFill(EnvironmentFill, "RightWallBounce", new Vector3(1.85f,1.66f,3.18f), new Color(.69f,.65f,.56f), .9f,3.8f);

            var oldDealer = LegacyDealer(_dealer);
            var catalog = Resources.Load<SigilStageAssets>(SigilStageAssets.ResourceName);
            var reaper = catalog != null ? catalog.Find("Reaper78Dealer") : null;
#if UNITY_EDITOR
            if (reaper == null)
                reaper = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LastGambleArt/Reaper78/Reaper78Dealer.prefab");
#endif
            if (showDealer && reaper != null)
            {
                Hide(oldDealer.GetComponentsInChildren<Renderer>(true), r => r.name != "DeckStack");
                _newDealer = Instantiate(reaper, oldDealer.transform);
                _newDealer.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f,11f,0f));
                _newDealer.transform.position += new Vector3(-.18f,0f,.87f);
                _added.Add(_newDealer);
            }

            if (!showDealer)
                oldDealer.SetActive(false);

            TableView view = game.MatchController.Table;
            RevolverView revolver = view.Revolver;
            Transform oldModel = revolver.transform.Find("Model");
            Hide(oldModel.GetComponentsInChildren<Renderer>(true), r => r.transform.parent.name != "Muzzle");
            _originalHammer = oldModel.Find("Hammer");
            GameObject prop = Place("RevolverProp", revolver.transform, Vector3.zero, Quaternion.identity);
            _prop = prop.transform;
            if (!exhibitRounds)
            {
                _prop.localScale = Vector3.Scale(_prop.localScale, new Vector3(.906f, .925f, .925f));
                Transform flash = _prop.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "FlashSocket");
                if (flash != null)
                    revolver.AlignSigilFlash(flash);
            }
            if (view.UseSigilPropPolish)
                SigilSilverProp.Attach(revolver,prop.transform);
            _drum = Part(prop.transform, "DrumVisualPivot");
            _hammer = Part(prop.transform, "HammerVisualPivot");

            _harness = Place("Harness", stage, Vector3.zero, Quaternion.identity);
            Place("CigaretteSet", stage, new Vector3(.67f,.768f,-.03f), Quaternion.Euler(0f,154f,0f));
            Place("MatchBox", stage, new Vector3(.70f,.769f,.105f), Quaternion.Euler(0f,-24f,0f));
            Place("TonicBottle", stage, new Vector3(.57f,.768f,.24f), Quaternion.Euler(0f,162f,0f));
            if (exhibitRounds)
            {
                Transform tray = new GameObject("CountOnlyRoundDisplay").transform;
                tray.SetParent(stage, false);
                tray.localPosition = new Vector3(-.57f,.769f,.055f);
                for (int i = 0; i < RevolverView.Chambers; i++)
                    _rounds.Add(Place("RedRound", tray, new Vector3(i*.027f,0f,0f),
                        Quaternion.identity).GetComponentInChildren<Renderer>());
            }
            _applied = true;
            RefreshCandles();
            UpdatePresentation();
        }

        private static Transform Part(Transform source, string name) =>
            source.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);

        private static void MakeFill(Transform parent, string name, Vector3 at, Color color, float energy, float range)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = at;
            var light = root.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = energy;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        public void SetApplied(bool show)
        {
            _applied = show;
            foreach (var entry in _old)
                if (entry.Key != null)
                    entry.Key.enabled = !show && entry.Value;
            foreach (var obj in _added)
                if (obj != null)
                    obj.SetActive(show);
            Stage.SetActive(show);
            _phase83?.SetVisible(show && _use83);
            if (_prop != null)
                _flow.MatchController.Table.Revolver.UseSigilFlashAnchor(show);
            if (show)
                UpdatePresentation();
        }

        public void SetRoundCount(int count)
        {
            for (int i = 0; i < _rounds.Count; i++)
            {
                Transform instance = _rounds[i].transform;
                while (instance.parent.name != "CountOnlyRoundDisplay")
                    instance = instance.parent;
                instance.gameObject.SetActive(i < count && _applied);
            }
        }

        internal void RefreshCandles()
        {
            foreach (var stale in _wax.Keys.Where(candle => candle == null).ToArray())
                _wax.Remove(stale);
            foreach (Renderer stale in _old.Keys.Where(renderer => renderer == null).ToArray())
                _old.Remove(stale);
            _added.RemoveAll(item => item == null);
            foreach (CandleView candle in _flow.MatchController.Table.GetComponentsInChildren<CandleView>())
            {
                if (_wax.ContainsKey(candle))
                    continue;
                Transform body = candle.transform.Find("Body");
                Hide(body.GetComponentsInChildren<Renderer>(true));
                var wax = Place("WaxCandle", candle.transform, Vector3.zero, Quaternion.identity);
                _wax.Add(candle, wax);
            }
        }

        private void LateUpdate()
        {
            if (!_applied || _flow == null)
                return;
            // FormWax already refreshes the current campaign on creation and retry.
            if (!_flow.MatchController.CurrentStage && Time.frameCount >= _nextCandleRefresh)
            {
                _nextCandleRefresh = Time.frameCount + 20;
                RefreshCandles();
            }
            UpdatePresentation();
        }

        private void UpdatePresentation()
        {
            SetRoundCount(_flow.PrototypeMatch?.Remaining ?? 0);
            _drum.localRotation = _flow.MatchController.Table.Revolver.Drum.localRotation;
            _hammer.localRotation = _originalHammer.localRotation;
            if (_use83)
            {
                _phase83.Update();
                return;
            }
            if (_spot != null)
            {
                Color visual = Color.Lerp(new Color(1f,.48f,.18f), _spot.color, .25f) *
                    Mathf.Clamp(_spot.intensity * 1.5f, .38f, 2.6f);
                _emission.SetColor("_EmissionColor", visual);
                _bulb.SetPropertyBlock(_emission);
            }
            var seated = _opponent.Current == OpponentId.Player2 ? _opponent.GetComponentInChildren<SigilHousewifeMotion>() : null;
            bool showHarness = _opponent.Current == OpponentId.Player2 && seated != null;
            if(_harness.activeSelf!=showHarness) _harness.SetActive(showHarness);
            if (showHarness)
            {
                var head = seated.Head;
                Vector3 at = Vector3.Lerp(_opponent.transform.position, head.position, .72f);
                at.y = head.position.y - .421f;
                _harness.transform.SetPositionAndRotation(at, _opponent.transform.rotation);
            }
        }

        private void OnDestroy()
        {
            _phase83?.Dispose();
            foreach (var entry in _old)
                if (entry.Key != null)
                    entry.Key.enabled = entry.Value;
            foreach (var obj in _added)
                if (obj != null)
                    Destroy(obj);
            if (Stage != null)
                Destroy(Stage);
        }
    }
}
