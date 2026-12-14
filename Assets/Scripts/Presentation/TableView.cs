using System.Collections;
using System.Collections.Generic;
using LastGamble.Core;
using LastGamble.Data;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed partial class TableView : MonoBehaviour
    {
        [SerializeField] private TableLayout layout;
        [SerializeField] private CardArt cardArt;
        [SerializeField] private Material cardFaceMaterial;
        [SerializeField] private Material cardEdgeMaterial;
        [SerializeField] private Material waxMaterial;
        [SerializeField] private Material flameMaterial;
        [Tooltip("아이템·총알·리볼버 임시 모델에 색을 입힐 기본 머티리얼")]
        [SerializeField] private Material litMaterial;
        [Tooltip("촛불이 꺼질 때 나는 연기 (반투명 파티클 머티리얼)")]
        [SerializeField] private Material smokeMaterial;
        [Tooltip("테이블 위 조명 (분위기·촛불 수에 따라 어두워진다)")]
        [SerializeField] private LampFlicker lamp;
        [SerializeField] private AudioDirector audioDirector;
        [SerializeField] private Light playerGlow;
        [SerializeField] private Light opponentGlow;
        [SerializeField] private Light potGlow;
        [SerializeField] private float glowBase = 0.03f;
        [SerializeField] private float glowPerCandle = 0.05f;
        [SerializeField] private float cardFlightTime = 0.5f;
        [SerializeField] private float flipTime = 0.42f;
        [Tooltip("쇼다운 때 상대 카드의 먼 쪽을 들어 주인공 쪽으로 기울이는 각도 (숫자가 잘 보이게)")]
        [SerializeField] private float revealTilt = 34f;

        private readonly Dictionary<int, Material> _faceMaterials = new Dictionary<int, Material>();
        private readonly List<CardView> _cards = new List<CardView>();
        private readonly List<CandleView>[] _candles = { new List<CandleView>(), new List<CandleView>() };
        private readonly List<BulletView>[] _bullets = { new List<BulletView>(), new List<BulletView>() };
        private readonly List<BulletView> _pot = new List<BulletView>();
        private readonly List<ItemView>[] _items = { new List<ItemView>(), new List<ItemView>() };
        private readonly Dictionary<Color, Material> _tinted = new Dictionary<Color, Material>();
        private Material _backMaterial;
        private Transform _objects;
        private Light _effectLight;
        private ParticleSystem _smoke;
        private RevolverView _revolver;
        private float _atmosphere = 1f;

        public TableLayout Layout => layout;

        public RevolverView Revolver => _revolver;

        public int GetLitCandleCount(Seat seat)
        {
            int count = 0;
            foreach (CandleView candle in _candles[(int)seat])
            {
                if (candle != null && candle.Lit)
                {
                    count++;
                }
            }

            return count;
        }

        private void OnDestroy()
        {
            ClearStock();
            foreach (Material material in _faceMaterials.Values)
                Destroy(material);
            foreach (Material material in _tinted.Values)
                Destroy(material);
            if (_backMaterial != null)
                Destroy(_backMaterial);
            if (_sigilBack != null)
                Destroy(_sigilBack);
        }

        private void Awake()
        {
            _objects = new GameObject("TableObjects").transform;
            _objects.SetParent(transform, false);

            var effect = new GameObject("EffectLight");
            effect.transform.SetParent(transform, false);
            _effectLight = effect.AddComponent<Light>();
            _effectLight.type = LightType.Point;
            _effectLight.range = 1.2f;
            _effectLight.intensity = 0f;
            _effectLight.shadows = LightShadows.None;

            _smoke = CreateSmoke();

            _revolver = RevolverView.Create(_objects, Tint, flameMaterial);
            Transform rest = layout.RevolverRest;
            if (rest != null)
            {
                _revolver.SetRest(rest.position, rest.rotation);
            }
            else
            {
                _revolver.SetRest(layout.Community.position + new Vector3(0.2f, 0.02f, 0.05f), Quaternion.Euler(0f, -90f, 90f));
            }

            _revolver.SnapToRest();
        }

        private ParticleSystem CreateSmoke() => CreateSmoke(transform,"CandleSmoke");

        internal ParticleSystem CreateSmoke(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent,false);
            var smoke = go.AddComponent<ParticleSystem>();
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = smoke.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.07f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.024f);
            main.startColor = new Color(0.62f, 0.6f, 0.58f, 0.55f);
            main.gravityModifier = -0.03f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            ParticleSystem.EmissionModule emission = smoke.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.004f;
            ParticleSystem.SizeOverLifetimeModule size = smoke.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 2.6f));
            ParticleSystem.ColorOverLifetimeModule color = smoke.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            if (smokeMaterial != null)
            {
                renderer.sharedMaterial = smokeMaterial;
            }

            return smoke;
        }

        public void DipLamp(float amount)
        {
            if (lamp != null)
            {
                lamp.Dip(amount);
            }
        }

        public void SetAtmosphere(float brightness, Color lampColor)
        {
            _atmosphere = brightness;
            if (lamp != null)
            {
                lamp.SetColor(lampColor);
            }

            UpdateGlow();
        }


        public IEnumerator UseItem(Seat seat, ItemType item)
        {
            List<ItemView> list = _items[(int)seat];
            ItemView view = list.Find(v => v != null && v.Item == item);
            Vector3 position = view != null ? view.transform.position : layout.GetItemPosition(seat, 0);
            if (view != null)
            {
                list.Remove(view);
                StartCoroutine(Tween.Move(view.transform, position + Vector3.up * 0.12f, Quaternion.Euler(0f, 90f, 0f), 0.35f));
            }

            Sound(a => a.PlayItem(item));
            Color color = item == ItemType.Lighter ? new Color(1f, 0.75f, 0.35f) : item == ItemType.Cigarette ? new Color(1f, 0.45f, 0.15f) : new Color(1f, 0.12f, 0.08f);
            float intensity = item == ItemType.Stimulant ? 2.4f : 1.4f;
            Vector3 flashAt = item == ItemType.Stimulant ? layout.Community.position + Vector3.up * 0.4f : position + Vector3.up * 0.15f;
            yield return Flash(flashAt, color, intensity, item == ItemType.Stimulant ? 1.1f : 0.7f);
            if (view != null)
            {
                Destroy(view.gameObject);
            }

        }

        public void SyncItems(ItemInventory inventory)
        {
            foreach (Seat seat in new[] { Seat.Player, Seat.Opponent })
            {
                List<ItemView> list = _items[(int)seat];
                foreach (ItemView view in list)
                {
                    if (view != null)
                    {
                        Destroy(view.gameObject);
                    }
                }

                list.Clear();
                if (inventory == null)
                {
                    continue;
                }

                foreach (ItemType item in inventory.Get(seat))
                {
                    list.Add(ItemView.Create(_objects, item, Tint));
                }

                for (int i = 0; i < list.Count; i++)
                {
                    list[i].Slot = i;
                    list[i].transform.SetPositionAndRotation(layout.GetItemPosition(seat, i), Quaternion.identity);
                }
            }
        }

        private int FreeSlot(Seat seat)
        {
            List<ItemView> list = _items[(int)seat];
            for (int slot = 0; ; slot++)
            {
                if (!list.Exists(v => v != null && v.Slot == slot))
                {
                    return slot;
                }
            }
        }

        public IEnumerator Flash(Vector3 position, Color color, float intensity, float duration)
        {
            _effectLight.transform.position = position;
            _effectLight.color = color;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = elapsed / duration;
                _effectLight.intensity = intensity * (k < 0.2f ? k / 0.2f : 1f - (k - 0.2f) / 0.8f);
                yield return null;
            }

            _effectLight.intensity = 0f;
        }

        private Material Tint(Color color, float smoothness)
        {
            if (!_tinted.TryGetValue(color, out Material material))
            {
                material = new Material(litMaterial != null ? litMaterial : waxMaterial) { name = "Item " + color };
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", smoothness);
                _tinted[color] = material;
            }

            return material;
        }


        public IEnumerator CollectCards(float tempo = 1f)
        {
            if (UseAutomaticSigilCards)
            {
                yield return CollectAutomaticCards();
                yield break;
            }
            var moves = new List<IEnumerator>();
            foreach (CardView view in _cards)
            {
                if (view != null && view.gameObject.activeSelf)
                {
                    moves.Add(view.MoveTo(layout.Deck.position, CardView.Orientation(layout.Deck.rotation, false), cardFlightTime*tempo, 0.05f));
                }
            }

            yield return Tween.All(this, moves);
            DestroyCards();
        }

        public void DestroyCards()
        {
            ClearStock();
            if (TryGetComponent(out SigilAshEffect ash)) ash.ResetEffect();
            foreach (CardView view in _cards)
            {
                if (view != null)
                {
                    view.gameObject.SetActive(false);
                    Destroy(view.gameObject);
                }
            }

            _cards.Clear();
            _sigilReturns.Clear();
            _sigilVeil?.Hide();
            System.Array.Clear(_sigilRow, 0, _sigilRow.Length);
            System.Array.Clear(_sigilParked, 0, _sigilParked.Length);
            _extra=null;
            _sigilBoard = null;
        }

        private void Sound(System.Action<AudioDirector> play)
        {
            if (audioDirector != null)
            {
                play(audioDirector);
            }
        }

        private Material GetBackMaterial()
        {
            if (_backMaterial == null)
            {
                _backMaterial = CreateCardMaterial(cardArt != null ? cardArt.Back : PixelArt.GetRuntimeBack(), "Back");
            }

            return _backMaterial;
        }

        private Material CreateCardMaterial(Texture2D texture, string name)
        {
            var material = new Material(cardFaceMaterial) { name = name };
            material.SetTexture("_BaseMap", texture);
            material.SetTexture("_EmissionMap", texture);
            return material;
        }


        public void SetupCandles(int playerCount, int opponentCount)
        {
            DestroyCandles();
            for (int i = 0; i < playerCount; i++)
            {
                _candles[(int)Seat.Player].Add(CandleView.Create(_objects, waxMaterial, flameMaterial));
            }

            for (int i = 0; i < opponentCount; i++)
            {
                _candles[(int)Seat.Opponent].Add(CandleView.Create(_objects, waxMaterial, flameMaterial));
            }

            SnapCandles();
        }

        public IEnumerator ExtinguishCandle(Seat seat,bool localOnly=false)
        {
            List<CandleView> row = _candles[(int)seat];
            for (int i = row.Count - 1; i >= 0; i--)
            {
                if (row[i] != null && row[i].Lit)
                {
                    row[i].Extinguish(_smoke);
                    break;
                }
            }

            Sound(a => a.PlayExtinguish());
            if(!localOnly) DipLamp(0.25f);
            UpdateGlow();
            yield return new WaitForSeconds(0.75f);
        }

        public IEnumerator RelightCandle(Seat seat)
        {
            List<CandleView> row = _candles[(int)seat];
            CandleView target = row.Find(c => c != null && !c.Lit);
            if (target == null)
            {
                yield break;
            }

            target.Relight();
            Sound(a => a.PlayRelight());
            UpdateGlow();
            yield return Flash(target.FlamePosition + Vector3.up * 0.05f, new Color(1f, 0.75f, 0.35f), 1.6f, 0.8f);
        }

        public void SyncCandles(CandleLedger ledger)
        {
            bool changed = false;
            foreach (Seat seat in new[] { Seat.Player, Seat.Opponent })
            {
                List<CandleView> row = _candles[(int)seat];
                changed |= Resize(row, ledger.GetStarting(seat), () => CandleView.Create(_objects, waxMaterial, flameMaterial));
                int lit = ledger.Get(seat);
                for (int i = 0; i < row.Count; i++)
                {
                    bool shouldLight = i < lit;
                    if (row[i].Lit != shouldLight)
                    {
                        row[i].SetLit(shouldLight);
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                Debug.LogError("[TableView] 촛불이 장부(CandleLedger)와 달라 바로잡았다. 연출 버그.");
                SnapCandles();
            }
        }

        public void DestroyCandles()
        {
            foreach (List<CandleView> row in _candles)
            {
                DestroyAll(row);
            }

            UpdateGlow();
        }

        private void SnapCandles()
        {
            foreach (Seat seat in new[] { Seat.Player, Seat.Opponent })
            {
                List<CandleView> row = _candles[(int)seat];
                for (int i = 0; i < row.Count; i++)
                {
                    row[i].transform.SetPositionAndRotation(layout.GetCandlePosition(seat, i), Quaternion.identity);
                }
            }

            UpdateGlow();
        }


        public void SetupBullets(int playerCount, int opponentCount)
        {
            DestroyBullets();
            for (int i = 0; i < playerCount; i++)
            {
                _bullets[(int)Seat.Player].Add(BulletView.Create(_objects, Tint));
            }

            for (int i = 0; i < opponentCount; i++)
            {
                _bullets[(int)Seat.Opponent].Add(BulletView.Create(_objects, Tint));
            }

            SnapBullets();
        }

        public void DestroyBullets()
        {
            DestroyAll(_bullets[0]);
            DestroyAll(_bullets[1]);
            DestroyAll(_pot);
            UpdateGlow();
        }

        private void SnapBullets()
        {
            ForEachBulletTarget((bullet, position, rotation) => bullet.transform.SetPositionAndRotation(position, rotation));
            UpdateGlow();
        }

        private void ForEachBulletTarget(System.Action<BulletView, Vector3, Quaternion> action)
        {
            foreach (Seat seat in new[] { Seat.Player, Seat.Opponent })
            {
                List<BulletView> row = _bullets[(int)seat];
                for (int i = 0; i < row.Count; i++)
                {
                    action(row[i], layout.GetBulletPosition(seat, i), Quaternion.identity);
                }
            }

            for (int i = 0; i < _pot.Count; i++)
            {
                action(_pot[i], layout.GetPotPosition(i, _pot.Count), BulletView.LyingRotation(90f + (i * 37 % 11 - 5)));
            }
        }


        private bool Resize<T>(List<T> list, int target, System.Func<T> create) where T : Component
        {
            bool changed = false;
            while (list.Count < target)
            {
                list.Add(create());
                changed = true;
            }

            while (list.Count > target)
            {
                Destroy(list[list.Count - 1].gameObject);
                list.RemoveAt(list.Count - 1);
                changed = true;
            }

            return changed;
        }

        private void UpdateGlow()
        {
            int mine = GetLitCandleCount(Seat.Player);
            SetGlow(playerGlow, mine);
            SetGlow(opponentGlow, GetLitCandleCount(Seat.Opponent));
            if (potGlow != null)
            {
                potGlow.intensity = _pot.Count > 0 ? glowBase + 0.015f * _pot.Count : 0f;
            }

            if (lamp != null)
            {
                int starting = Mathf.Max(1, _candles[(int)Seat.Player].Count);
                lamp.Dimming = _atmosphere * (0.65f + 0.35f * Mathf.Clamp01(mine / (float)starting));
            }
        }

        private void SetGlow(Light light, int count)
        {
            if (light != null)
            {
                light.intensity = count > 0 ? _waxLight*(glowBase + glowPerCandle * count) : 0f;
            }
        }

        private static void DestroyAll<T>(List<T> list) where T : Component
        {
            foreach (T item in list)
            {
                if (item != null)
                {
                    Destroy(item.gameObject);
                }
            }

            list.Clear();
        }
    }
}
