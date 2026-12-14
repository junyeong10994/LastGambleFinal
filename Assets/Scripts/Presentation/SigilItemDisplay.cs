using System.Collections;
using System.Collections.Generic;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    internal sealed class SigilItemDisplay : MonoBehaviour
    {
        private readonly GameObject[,] _props = new GameObject[2,3];

        // Left/right are camera space. Put each case under the hand that carries
        // the case, not under the hand that takes out its contents.
        private Vector3 NearSeat(Seat seat,SigilItemKind kind)
        {
            if (seat==Seat.Player)
                return kind switch {
                    SigilItemKind.CigaretteSet => new Vector3(-.267f,.769f,-.407f),
                    SigilItemKind.MatchBox => new Vector3(-.393f,.769f,-.413f),
                    _ => new Vector3(.359f,.769f,-.416f)
                };
            var actor=GetComponentInParent<Environment82Preview>()?.Opponent;
            if (actor==null) actor=FindFirstObjectByType<Environment82Preview>()?.Opponent;
            var role=actor!=null ? actor.Current : OpponentId.Player2;
            float depth=role==OpponentId.Player3 ? .438f : role==OpponentId.Player4 ? .456f : .474f;
            float lane=role==OpponentId.Player3 ? .257f : role==OpponentId.Player4 ? .244f : .231f;
            return kind switch {
                SigilItemKind.CigaretteSet => new Vector3(-lane,.769f,depth+(role==OpponentId.Player3 ? .032f : 0)),
                SigilItemKind.MatchBox when role is OpponentId.Player2 or OpponentId.Player3 or OpponentId.Player4 => new Vector3(.146f,.769f,.493f),
                SigilItemKind.MatchBox => new Vector3(-lane-.064f,.769f,depth+.079f),
                _ => new Vector3(lane,.769f,role==OpponentId.Player3?.492f:role==OpponentId.Player4?.491f:depth)
            };
        }

        internal IEnumerator Sync(SigilMatch match, SigilStageAssets assets, bool useAsh, System.Action<string> beat, FateStage stageFX=null)
        {
            if (assets == null) yield break;
            var arrivals = new List<(Transform, SigilAshEffect.Profile)>(6);
            foreach (var seat in new[] {Seat.Player,Seat.Opponent})
            {
                for (int i = 0; i < _props.GetLength(1); i++)
                {
                    var kind = (SigilItemKind)i;
                    bool held = match.HasItem(seat,kind);
                    var prop = _props[(int)seat,i];
                    if (held && prop == null)
                    {
                        var prefab = assets.Find(kind.ToString());
                        if (prefab == null) continue;
                        prop = Instantiate(prefab,transform);
                        prop.name = $"Held_{seat}_{kind}";
                        bool player = seat == Seat.Player;
                        float x = player ? .41f + .045f*i : -.49f - .045f*i;
                        float z = player ? -.30f - .063f*i : .33f + .063f*i;
                        if (!player && kind == SigilItemKind.TonicBottle)
                        {
                            x -= .07f;
                            z -= .03f;
                        }
                        prop.transform.SetLocalPositionAndRotation(new Vector3(x,.769f,z),
                            Quaternion.Euler(0f,player ? 163f : -17f,0f));
                        if (LastGamble.Game.LaunchOptions.CurrentStage && kind==SigilItemKind.MatchBox &&
                            (player || NearSeat(seat,kind).x>0))
                        {
                            // The approved model's rest drawer is 27 mm out. Seat it once before assembly.
                            var drawer=System.Array.Find(prop.GetComponentsInChildren<Transform>(true),
                                node=>node.name=="SlidingDrawer" || node.name.StartsWith("SlidingDrawer."));
                            if(drawer) drawer.localPosition+=Vector3.right*.027f;
                        }
                        _props[(int)seat,i] = prop;
                        prop.SetActive(false);
                    }
                    if (prop == null) continue;
                    bool newlyHeld = held && !prop.activeSelf;
                    if(held && LastGamble.Game.LaunchOptions.CurrentStage)
                    {
                        prop.transform.localPosition=NearSeat(seat,kind);
                        // The hinge is on -Z. Point the opening (+Z) towards the seated camera.
                        if(newlyHeld && kind==SigilItemKind.CigaretteSet)
                        {
                            var cam=Camera.main;
                            var toward=cam ? cam.transform.position-prop.transform.position : Vector3.back;
                            prop.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(toward,Vector3.up));
                            var hinge=System.Array.Find(prop.GetComponentsInChildren<Transform>(true),v=>v.name.StartsWith("LidHinge"));
                            if(hinge)hinge.rotation=prop.transform.rotation*Quaternion.AngleAxis(-142f,Vector3.right);
                        }
                        if (kind==SigilItemKind.MatchBox && (seat==Seat.Player || prop.transform.localPosition.x>0))
                            prop.transform.localRotation=Quaternion.Euler(0,seat==Seat.Player?179f:15f,0);
                    }
                    prop.SetActive(held);
                    if (newlyHeld) arrivals.Add((prop.transform,SigilAshEffect.Profile.Inventory));
                }
            }
            if(match.Fate && stageFX)stageFX.AddGifts(arrivals);
            if (!useAsh || arrivals.Count == 0) yield break;
            beat?.Invoke("SigilAshInventoryStarted");
            bool signaled = false;
            yield return SigilAshEffect.For(this).Play(arrivals,true,LastGamble.Game.LaunchOptions.CurrentStage ? 2.08f : .72f,t =>
            {
                if (t < .58f || signaled) return;
                signaled = true;
                beat?.Invoke("SigilAshInventoryMid");
            });
            beat?.Invoke("SigilAshInventoryEnded");
        }

        internal void Depart194(List<(Transform,SigilAshEffect.Profile)> targets)
        {
            foreach(var prop in _props)if(prop && prop.activeInHierarchy)targets.Add((prop.transform,SigilAshEffect.Profile.Inventory));
        }
        internal void ClearAshInventory()
        {
            if (TryGetComponent(out SigilAshEffect ash)) ash.ResetEffect();
            foreach (var prop in _props)
                if (prop != null) prop.SetActive(false);
        }

        internal Transform Get(Seat seat,SigilItemKind kind)
        {
            var prop = _props[(int)seat,(int)kind];
            return prop != null ? prop.transform : null;
        }

        internal IEnumerator Remove(Seat seat,SigilItemKind kind,bool useAsh,System.Action<string> beat)
        {
            var prop = Get(seat,kind);
            if (prop == null) yield break;
            if (useAsh && prop.gameObject.activeInHierarchy)
            {
                beat?.Invoke($"SigilAshItemStarted_{seat}_{kind}");
                bool signaled = false;
                yield return SigilAshEffect.For(this).Play(prop,SigilAshEffect.Profile.Inventory,false,LastGamble.Game.LaunchOptions.CurrentStage ? 1.26f : .66f,t =>
                {
                    if (t < .38f || signaled) return;
                    signaled = true;
                    beat?.Invoke($"SigilAshItemMid_{seat}_{kind}");
                },hideAtEnd:true);
                beat?.Invoke($"SigilAshItemEnded_{seat}_{kind}");
            }
            prop.gameObject.SetActive(false);
        }
    }
}
