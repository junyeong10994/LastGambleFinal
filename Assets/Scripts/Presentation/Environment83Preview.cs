using System;
using System.Collections.Generic;
using System.Linq;
using LastGamble.Core;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LastGamble.Presentation
{
    public sealed partial class Environment82Preview
    {
        private const string Phase83Key = "LastGamble.Environment83.Interactive";
        private bool _use83;
        private Environment83Look _phase83;

        public Environment83Look Look83 => _phase83;


        public void SetPhase83(bool enabled)
        {
            if (_use83 == enabled)
                return;
            if (enabled && _phase83 == null)
                _phase83 = new Environment83Look(this);
            _use83 = enabled;
            _phase83.SetVisible(_applied && enabled);
            if (_applied)
                UpdatePresentation();
        }

        public sealed class Environment83Look : IDisposable
        {
            private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
            private static readonly Color Warm = new Color(1f,.78f,.47f);
            private static readonly Color Cool = new Color(.60f,.74f,1f);
            private readonly Environment82Preview _preview;
            private readonly TableView _table;
            private readonly Transform _pendant;
            private readonly Transform _socket;
            private readonly MeshRenderer _shade;
            private readonly Material _shadeOriginal, _bulbOriginal, _shadeLight, _bulbLight;
            private readonly Transform _deck, _stack;
            private readonly Light _key, _back, _bounce, _rim, _last;
            private readonly (Light Light, LightShadows Shadows)[] _secondaryShadows;
            private readonly Vector3 _lampAt, _lampScale, _keyAt, _deckAt, _stackAt, _dealerAt, _rimAt, _bounceAt;
            private readonly Quaternion _deckRotation, _stackRotation, _dealerRotation;
            private readonly Color _rimColor, _backColor, _bounceColor;
            private readonly float _rimIntensity, _rimRange, _backIntensity, _bounceIntensity, _keyStrength;
            private readonly ReaperMotion _dealer;
            private readonly float _dealerEye;
            private readonly GameObject[] _props;
            private readonly Environment83Batches _batches;
            private readonly Environment83Harness _opponentHarness;
            private readonly Environment83Harness _playerHarness;
            private readonly MaterialPropertyBlock _previousBulb = new MaterialPropertyBlock();
            private Animator _player;
            private bool _visible;
            internal SigilDefeatExit DefeatExit { get; private set; }

            public enum Mood { Normal, Omen, LastCandle, Boss }

            public Mood CurrentMood { get; private set; }
            public bool PropsVisible { get; private set; }
            public Transform Bulb => _preview._bulb.transform;
            public Light Key => _key;
            public int BatchCount => _batches.BatchCount;
            public Transform Deck => _deck;
            public Transform DeckVisual => _stack;
            public float CandleAccent => _last.enabled ? _last.intensity : 0f;

            internal Environment83Look(Environment82Preview preview)
            {
                _preview = preview;
                _table = preview._flow.MatchController.Table;
                Transform stage = preview.Stage.transform;
                _pendant = stage.Find("PendantLamp82");
                _socket = Part(_pendant, "LightSocket");
                _shade = Part(_pendant,"OuterShade").GetComponent<MeshRenderer>();
                _shadeOriginal = _shade.sharedMaterial;
                _bulbOriginal = preview._bulb.sharedMaterial;
                _shadeLight = new Material(_shadeOriginal) { name = "Phase83 Shade Reflectance" };
                _shadeLight.SetTexture("_EmissionMap", _shadeOriginal.GetTexture("_BaseMap"));
                _shadeLight.EnableKeyword("_EMISSION");
                _bulbLight = new Material(_bulbOriginal) { name = "Phase83 Warm Practical" };
                _bulbLight.EnableKeyword("_EMISSION");
                _bulbLight.SetColor("_BaseColor", new Color(.52f,.29f,.13f));
                _bulbLight.SetFloat("_Smoothness", .09f);
                _key = preview._spot;
                _lampAt = _pendant.localPosition;
                _lampScale = _pendant.localScale;
                _keyAt = _key.transform.localPosition;
                _keyStrength = _key.shadowStrength;
                _back = preview.EnvironmentFill.Find("RearWallWash").GetComponent<Light>();
                _bounce = preview.EnvironmentFill.Find("LeftPipeBounce").GetComponent<Light>();
                _backColor = _back.color;
                _bounceColor = _bounce.color;
                _bounceAt = _bounce.transform.localPosition;
                _backIntensity = _back.intensity;
                _bounceIntensity = _bounce.intensity;
                _rim = Part(LegacyDealer(preview.Dealer).transform, "DealerRimLight").GetComponent<Light>();
                _rimAt = _rim.transform.localPosition;
                _rimColor = _rim.color;
                _rimIntensity = _rim.intensity;
                _rimRange = _rim.range;
                _last = new GameObject("LastCandleBounce83").AddComponent<Light>();
                _last.transform.SetParent(stage,false);
                _last.type = LightType.Point;
                _last.shadows = LightShadows.None;
                _last.range = .72f;
                _last.color = new Color(1f,.64f,.34f);
                _last.enabled = false;
                _secondaryShadows = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(light => light.gameObject.scene == stage.gameObject.scene && light != _key && light.shadows != LightShadows.None)
                    .Select(light => (light, light.shadows)).ToArray();
                _dealer = preview.NewDealer != null ? preview.NewDealer.GetComponent<ReaperMotion>() : null;
                _dealerAt = _dealer != null ? _dealer.transform.localPosition : Vector3.zero;
                _dealerRotation = _dealer != null ? _dealer.transform.localRotation : Quaternion.identity;
                _dealerEye = _dealer != null ? _dealer.EyeIntensity : 0f;
                _deck = _table.Layout.Deck;
                _deckAt = _deck.localPosition;
                _deckRotation = _deck.localRotation;
                _stack = Part(LegacyDealer(preview.Dealer).transform, "DeckStack");
                _stackAt = _stack.localPosition;
                _stackRotation = _stack.localRotation;
                _props = new[] { "CigaretteSet82", "MatchBox82", "TonicBottle82" }
                    .Select(name => stage.Find(name).gameObject).ToArray();
                _batches = new Environment83Batches(stage.Find("BasementRoom82"));
                _opponentHarness = new Environment83Harness(preview._harness);
                var playerHarness = Object.Instantiate(Asset("Harness"), stage);
                playerHarness.name = "PlayerHarness83";
                _playerHarness = new Environment83Harness(playerHarness);
                playerHarness.SetActive(false);
            }

            public void ShowProps(bool visible)
            {
                PropsVisible = visible;
                foreach (var prop in _props)
                    prop.SetActive(!_visible || visible);
            }

            internal SigilDefeatExit TryBeginDefeatExit()
            {
                if (!_visible || DefeatExit != null)
                    return null;
                var view = _preview.Opponent;
                if (!_opponentHarness.CanFit)
                    return null;
                _table.TryGetComponent(out SigilInjuryView injuries);
                DefeatExit = SigilDefeatExit.Create(view,view.transform.Find("IndustrialChair82"),
                    _opponentHarness.Root,_preview.Stage.transform.Find("BasementRoom82"),injuries);
                return DefeatExit;
            }

            private void PositionDeck()
            {
                var position = new Vector3(-.700f, .792f, .135f);
                var rotation = Quaternion.Euler(0f, 16f, 0f);
                _deck.SetPositionAndRotation(position, rotation);
                _stack.SetPositionAndRotation(position - Vector3.up * .012f, rotation);
            }

            internal void ResetDefeatExit()
            {
                DefeatExit?.Restore();
                DefeatExit = null;
            }

            internal void SetVisible(bool show)
            {
                if (_visible == show)
                    return;
                _visible = show;
                _batches.Show(show);
                _preview.EnvironmentFill.Find("RightWallBounce").gameObject.SetActive(!show);
                foreach (var entry in _secondaryShadows)
                    if (entry.Light != null)
                        entry.Light.shadows = show ? LightShadows.None : entry.Shadows;
                if (show)
                {
                    _pendant.localPosition = _lampAt + Vector3.up * .032f;
                    _pendant.localScale = Vector3.Scale(_lampScale, new Vector3(.88f,.93f,.88f));
                    _key.transform.position = _socket.position;
                    _key.shadowStrength = .73f;
                    _preview._bulb.GetPropertyBlock(_previousBulb);
                    _preview._bulb.SetPropertyBlock(null);
                    _preview._bulb.sharedMaterial = _bulbLight;
                    _shade.sharedMaterial = _shadeLight;
                    if (_dealer != null)
                    {
                        Vector3 home = new Vector3(-1.01f, _dealer.transform.position.y, .79f);
                        Vector3 inward = new Vector3(0f, home.y, -.02f) - home;
                        _dealer.transform.SetPositionAndRotation(home,
                            Quaternion.LookRotation(inward) * Quaternion.Euler(0, 11f, 0));
                        _rim.transform.position = _dealer.transform.position + new Vector3(.57f,1.83f,.24f);
                        _rim.range = 1.48f;
                        _dealer.EyeIntensity = .48f;
                    }
                    PositionDeck();
                    ShowProps(false);
                    return;
                }
                ResetDefeatExit();
                _pendant.localPosition = _lampAt;
                _pendant.localScale = _lampScale;
                _key.transform.localPosition = _keyAt;
                _key.shadowStrength = _keyStrength;
                _preview._bulb.sharedMaterial = _bulbOriginal;
                _preview._bulb.SetPropertyBlock(_previousBulb);
                _shade.sharedMaterial = _shadeOriginal;
                if (_dealer != null)
                {
                    _dealer.transform.SetLocalPositionAndRotation(_dealerAt, _dealerRotation);
                    _dealer.EyeIntensity = _dealerEye;
                }
                _rim.transform.localPosition = _rimAt;
                _rim.color = _rimColor;
                _rim.intensity = _rimIntensity;
                _rim.range = _rimRange;
                _back.color = _backColor;
                _back.intensity = _backIntensity;
                _bounce.color = _bounceColor;
                _bounce.intensity = _bounceIntensity;
                _bounce.transform.localPosition = _bounceAt;
                _last.enabled = false;
                _deck.SetLocalPositionAndRotation(_deckAt,_deckRotation);
                _stack.SetLocalPositionAndRotation(_stackAt,_stackRotation);
                _opponentHarness.ResetParts();
                _playerHarness.Root.SetActive(false);
                ShowProps(false);
            }

            internal void Update()
            {
                if (!_visible)
                    return;
                bool boss = _preview.Opponent.Current == OpponentId.Reaper;
                int player = _table.GetLitCandleCount(Seat.Player);
                int opponent = _table.GetLitCandleCount(Seat.Opponent);
                Color keyColor = _key.color;
                bool omen = keyColor.b > keyColor.r + .12f;
                CurrentMood = boss ? Mood.Boss : omen ? Mood.Omen :
                    (player == 1 || opponent == 1) ? Mood.LastCandle : Mood.Normal;
                Color practical = omen ? Color.Lerp(Cool,keyColor,.40f) : Warm;
                float power = Mathf.Clamp(_key.intensity / 1.75f, .26f, 1.35f);
                _bulbLight.SetColor(Emission, practical * (2.9f * power));
                _shadeLight.SetColor(Emission, practical * (.33f * power));
                _back.color = omen ? new Color(.58f,.63f,.74f) : new Color(.82f,.70f,.58f);
                float exitDarkness = DefeatExit?.Darkness ?? 0f;
                _back.intensity = (CurrentMood == Mood.LastCandle ? 1.22f : 1.72f)
                    * Mathf.Lerp(1f,SigilFinish.Enabled ? .105f : .025f,exitDarkness);
                _bounce.transform.localPosition = boss ? new Vector3(.63f,1.57f,1.46f) : _bounceAt;
                _bounce.color = boss || omen ? new Color(.57f,.64f,.78f) : _bounceColor;
                _bounce.intensity = (boss ? .94f : CurrentMood == Mood.LastCandle ? .58f : 1.04f)
                    * Mathf.Lerp(1f,.38f,exitDarkness);
                _rim.color = omen ? new Color(.58f,.67f,.83f) : new Color(.80f,.62f,.49f);
                _rim.intensity = omen ? .93f : 1.13f;
                _last.enabled = CurrentMood == Mood.LastCandle;
                if (_last.enabled)
                {
                    Seat at = player == 1 ? Seat.Player : Seat.Opponent;
                    Vector3 row = _table.Layout.GetCandlePosition(at,0);
                    CandleView lit = null;
                    float nearest = .045f;
                    foreach (var candle in _preview._wax.Keys)
                    {
                        if (candle == null || !candle.Lit)
                            continue;
                        float distance = (candle.transform.position - row).sqrMagnitude;
                        if (distance < nearest)
                        {
                            nearest = distance;
                            lit = candle;
                        }
                    }
                    if (lit != null)
                        _last.transform.position = lit.FlamePosition + Vector3.up * .034f;
                    _last.intensity = lit != null ? .52f : 0f;
                }

                OpponentView view = _preview.Opponent;
                Animator occupant = view.GetComponentInChildren<SigilHousewifeMotion>()?.GetComponent<Animator>();
                if (DefeatExit?.Concealed != true)
                    _opponentHarness.Fit(occupant,view.transform.Find("IndustrialChair82"),view.Current,
                        DefeatExit?.Tension ?? 0f);
                _playerHarness.Fit(_player, _preview.Stage.transform.Find("IndustrialChair82"), null);
            }

            public void Dispose()
            {
                ResetDefeatExit();
                if (_visible && _preview.Stage != null && _key != null && _deck != null && _stack != null)
                    SetVisible(false);
                _batches.Dispose();
                Object.Destroy(_shadeLight);
                Object.Destroy(_bulbLight);
            }
        }
    }
}
