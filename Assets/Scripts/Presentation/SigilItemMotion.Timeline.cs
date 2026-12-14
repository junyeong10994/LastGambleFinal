using UnityEngine;

namespace LastGamble.Presentation
{
    internal sealed partial class SigilItemMotion
    {
        private void PlayAudio(float previous,float current)
        {
            void At(float time,SigilCue cue)
            {
                if (previous < time && current >= time) _audio?.Invoke(cue);
            }

            switch (Current)
            {
                case Item.CigaretteSet:
                    At(.20f,SigilCue.Pack);
                    At(.65f,SigilCue.Lighter);
                    At(.74f,SigilCue.SmokeBreath);
                    At(.94f,SigilCue.Pack);
                    break;
                case Item.MatchBox:
                    At(_consuming ? .33f : .24f,SigilCue.MatchDrawer);
                    At(.55f,SigilCue.MatchStrike);
                    At(.88f,SigilCue.MatchDrawer);
                    break;
                case Item.TonicBottle:
                    At(.20f,SigilCue.GlassPick);
                    At(.36f,SigilCue.BottleCap);
                    At(.62f,SigilCue.Drink);
                    At(.96f,SigilCue.GlassDown);
                    break;
            }
        }

        private void Apply(float t)
        {
            float lift = Gate(t,.18f,.35f,.83f,.96f);
            if (PoseSheet)
            {
                // Zero velocity and acceleration at pickup and set-down.
                float u = Mathf.Clamp01(t < .5f ? (t-.18f)/.17f : (.96f-t)/.13f);
                lift = u*u*u*(10f+u*(6f*u-15f));
            }
            if (_consuming && t>=.35f) lift=1f;
            Set(_root,Mix(_rootRest,_work,lift,.017f));
            Look = 12f * Gate(t,.05f,.30f,.49f,.80f);
            switch (Current)
            {
                case Item.CigaretteSet:
                    Cigarette(t);
                    break;
                case Item.MatchBox:
                    Matches(t);
                    break;
                case Item.TonicBottle:
                    Tonic(t);
                    break;
            }
        }

        private void Cigarette(float t)
        {
            float open = Gate(t,.19f,.32f,.88f,.96f);
            _hinge.localRotation = _hingeLocal.rotation * Quaternion.AngleAxis(49f * (1f - open),Vector3.right);
            SetLocal(_piece,_pieceLocal);
            Pose stored = World(_piece);
            Vector3 away = Vector3.forward * _away;
            Vector3 axis = (_filter.bounds.center - _tip.position).normalized;
            Vector3 filter = _piece.InverseTransformPoint(_filter.bounds.center);
            Vector3 mouthEnd = _piece.InverseTransformPoint(_filter.bounds.center + axis * .009f);
            Quaternion turn = Quaternion.FromToRotation(axis,(-away - Vector3.right * .78f).normalized) * stored.rotation;
            float press = .72f * Gate(t,.47f,.56f,.84f,.93f);
            Vector3 lipPoint = _face != null ? _face.Mouth : _baseMouth;
            if (PoseSheet && _face != null && _stage==null)
                lipPoint = _face.FilterContact + away*.0005f; // seat-specific Face96 lip marker, account for the filter end
            else if (Polished) lipPoint += away * .006f;
            if (PoseSheet && _face == null && Camera.main != null)
            {
                // In first person the lips sit below the display. Anchor to the actual lens.
                lipPoint = Camera.main.ViewportToWorldPoint(new Vector3(.556f,-.032f,.24f));
                turn = Quaternion.FromToRotation(axis,(-away-Vector3.right*.58f-Vector3.up*.28f).normalized)*stored.rotation;
            }
            Pose lip = new Pose(lipPoint - turn * mouthEnd,turn);
            Pose lifted = new Pose(stored.position + axis * .047f, stored.rotation);
            Pose removed = t < .41f
                ? Mix(stored,lifted,Ease(t,.32f,.41f))
                : Mix(lifted,lip,Ease(t,.41f,.53f),.019f);
            if (_consuming)
            {
                var clear=lip;
                clear.position+=new Vector3(.054f,.024f,.092f*_away);
                Set(_piece,Mix(removed,clear,Ease(t,.856f,.895f),.004f));
            }
            else Set(_piece,Mix(removed,stored,Ease(t,.88f,.96f),.022f));

            SetLocal(_other,_otherLocal);
            Pose lighterRest = World(_other);
            Vector3 lightSocket = _other.InverseTransformPoint(_sparkPoint.position);
            Pose raised = new Pose(_tip.position + Vector3.right * (_side * .014f) - Vector3.up * .011f
                - lighterRest.rotation * lightSocket,lighterRest.rotation);
            Set(_other,Mix(lighterRest,raised,Gate(t,.58f,.65f,.73f,.83f),.022f));
            Vector3 outside = Vector3.right * _side;
            Vector3 pinch = _piece.TransformPoint(filter) + outside * .004f;
            Vector3 lightGrip = _other.position + Vector3.up * .023f + outside * (Polished ? .018f : .011f);
            float transfer = Gate(t,.51f,.58f,.83f,.89f);
            Vector3 hand = Vector3.Lerp(pinch,lightGrip,transfer)
                + Vector3.up * (.034f * 4f * transfer * (1f - transfer));
            float lightPinch = Gate(t,.55f,.58f,.82f,.87f);
            float cigarettePinch = Mathf.Max(Gate(t,.28f,.32f,.50f,.55f), Gate(t,.84f,.88f,.95f,.98f));
            Main = new HandCue(hand,Gate(t,.20f,.32f,.96f,1f),
                Mathf.Max(.92f * cigarettePinch,.78f * lightPinch),
                transfer > .70f ? HandCue.Grip.Edge : HandCue.Grip.Pinch, outside,
                Mathf.Lerp(.006f,.013f,transfer));
            Support = new HandCue(_root.position - outside * .028f + Vector3.up * .034f,
                Gate(t,.04f,.18f,.96f,1f),.59f,HandCue.Grip.Edge,-outside,.018f);
            if (UseAuthoredGrip) CigaretteGrips(t,outside,pinch,lightGrip,transfer);
            Look *= 1f - Ease(t,.43f,.58f);

            PlaceAuthored();
            _face?.SetItem(t < .45f ? _root.position : _tip.position,0f,press);
            Spark(_sparkPoint.position,.64f <= t && t < .73f,.59f);
            bool glowing = t >= .68f && t < .90f;
            PlaceVisual(_ember,_tip.position,glowing,.22f);
            if (StagedSmoke) Trail();
            else if (glowing && t < .86f && Elapsed >= _nextSmoke)
            {
                _nextSmoke = Elapsed + .090f;
                Emit(_tip.position,2);
            }
        }

        private void Matches(float t)
        {
            Vector3 slide = _hingeLocal.rotation * Vector3.right * .028f;
            float open = Gate(t,_consuming ? .33f : .24f,.43f,.77f,.94f);
            SetLocal(_hinge,new Pose(_hingeLocal.position + slide * open,_hingeLocal.rotation));
            SetLocal(_piece,_pieceLocal);
            Pose stored = World(_piece);
            Vector3 localTip = _piece.InverseTransformPoint(_tip.position);
            Vector3 outside = Vector3.right * _side;
            Vector3 wick = _candle.FlamePosition + new Vector3(-_side * .010f,-.010f,0f);
            Vector3 direction = new Vector3(_side * .61f,.11f,.78f * _away).normalized;
            Vector3 axis = (_tip.position - stored.position).normalized;
            Quaternion turn = Quaternion.FromToRotation(axis,direction) * stored.rotation;
            Pose towardWick = new Pose(wick - turn * localTip,turn);
            var drawn = new Pose(stored.position + Vector3.up * .025f - axis * .021f, stored.rotation);
            var strike = new Pose(_root.position + outside * .065f + Vector3.up * .038f,
                Quaternion.Slerp(stored.rotation,turn,.40f));
            Pose held = t < .49f ? Mix(stored,drawn,Ease(t,.43f,.49f))
                : t < .56f ? Mix(drawn,strike,Ease(t,.49f,.56f),.022f)
                : Mix(strike,towardWick,Ease(t,.56f,.70f),.036f);
            if (_consuming)
            {
                var withdrawn=held;
                withdrawn.position+=new Vector3(-_side*.043f,.009f,-_away*.035f);
                Set(_piece,Mix(held,withdrawn,Ease(t,.737f,.812f)));
            }
            else Set(_piece,Mix(held,stored,Ease(t,.78f,.91f),.042f));
            Vector3 drawerGrip = _hinge.position + _root.right * .047f + Vector3.up * .015f;
            Vector3 stem = _piece.position - (_tip.position - _piece.position).normalized
                * (Polished ? .019f : .024f) + outside * .004f;
            float matchGrip = Gate(t,.35f,.43f,.90f,.95f);
            Vector3 hand = Vector3.Lerp(drawerGrip,stem,matchGrip);
            Main = new HandCue(hand,Gate(t,.15f,.24f,.94f,1f),.90f,
                matchGrip > .72f ? HandCue.Grip.Pinch : HandCue.Grip.Edge,outside,Mathf.Lerp(.013f,.004f,matchGrip));
            Support = new HandCue(_root.position - _root.right * .041f + Vector3.up * .020f,
                Gate(t,.035f,.18f,.94f,1f),.65f,HandCue.Grip.Edge,-outside,.017f);
            if (UseAuthoredGrip) MatchGrips(t,outside,drawerGrip,stem,matchGrip);
            Look += 18f * Gate(t,.43f,.65f,.80f,.98f);

            PlaceAuthored();
            _face?.SetItem(t < .51f ? _hinge.position : wick);
            Spark(_tip.position,.55f <= t && t < .80f,.53f);
            if (!IgnitionReached && t >= .70f)
            {
                IgnitionReached = CandleLit = true;
                if (_actualIgnition != null)
                    _actualIgnition(_candle);
                else
                {
                    _candle.SetPreviewLight(true);
                    _injuries?.BeginHealing(Actor,_candle);
                    PreviewIgnition?.Invoke(_candle);
                }
                _candleGlow.transform.position = _candle.FlamePosition + Vector3.up * .013f;
                _candleGlow.gameObject.SetActive(true);

            }
            if (CandleLit)
                _candleGlow.intensity = .066f + .014f * Mathf.Sin(Elapsed * 19f);
        }

        private void Tonic(float t)
        {
            Pose basePose = World(_root);
            Vector3 socket = _root.InverseTransformPoint(_tip.position);
            Vector3 outside = Vector3.right * _side;
            Vector3 lip = _face != null ? _face.Mouth + new Vector3(.004f,-.008f,.011f * _away)
                : _baseMouth + new Vector3(_side * .021f,-.021f,.018f);
            if (Polished) lip += Vector3.forward * (_away * .007f);
            if (UseAuthoredGrip && _away > 0f) lip += new Vector3(-.015f,-.029f,.060f);
            Quaternion turn = Quaternion.AngleAxis(_away * (Polished ? 51f : 58f),Vector3.right) * _work.rotation;
            float drink = Gate(t,.43f,.59f,.70f,.83f);
            if (PoseSheet)
            {
                // Pivot on the rim. Rotating the whole container about its base used to
                // carry the glass back into the actor and under the first-person lens.
                bool own = Actor == LastGamble.Core.Seat.Player;
                if (own && Camera.main != null)
                    lip = Camera.main.ViewportToWorldPoint(new Vector3(.538f,-.036f,.218f));
                turn = Quaternion.AngleAxis(-_away * (own ? 99f : 103f),Vector3.right) * _work.rotation;
                if (_consuming)
                {
                    float tilt = own ? 78f : 84f;
                    turn=Quaternion.AngleAxis(-_away*tilt,Vector3.right)*_work.rotation;
                    if (own) lip=Camera.main.ViewportToWorldPoint(new Vector3(.561f,.025f,.276f));
                    drink=Gate(t,.43f,.613f,.70f,.851f);
                }
                var q = Quaternion.Slerp(basePose.rotation,turn,drink);
                Vector3 rim = Vector3.Lerp(_tip.position,lip,drink);
                rim += (Vector3.up*.019f + Vector3.forward*(_away*.042f)) * (4f*drink*(1-drink));
                Set(_root,new Pose(rim - q * Vector3.Scale(socket,_root.lossyScale),q));
            }
            else Set(_root,Mix(basePose,new Pose(lip - turn * socket,turn),drink,.024f));

            SetLocal(_piece,_pieceLocal);
            Pose mounted = World(_piece);
            Pose removed = new Pose(_work.position + new Vector3(-_side * .122f,UseAuthoredGrip ? -.116f : .083f,-_away * .014f),
                _work.rotation * Quaternion.Euler(0f,78f,12f));
            if (_consuming) removed.position=_work.position+new Vector3(-.238f,.018f,-_away*.024f);
            float capOff = _consuming ? Ease(t,.36f,.5f) : Gate(t,.36f,.48f,.81f,.92f);
            float loosen = Gate(t,.30f,.38f,.85f,.93f);
            mounted.rotation = Quaternion.AngleAxis(65f * loosen,_root.up) * mounted.rotation;
            Set(_piece,Mix(mounted,removed,capOff,.025f));
            Vector3 radial = Vector3.ProjectOnPlane(outside,_root.up).normalized;
            // The amber glass body has a .028 m radius in the source asset.
            Vector3 bottleGrip = _root.position + _root.up * (Polished ? .048f : .056f)
                + radial * (Polished ? .036f : .032f);
            Main = new HandCue(bottleGrip,Gate(t,.035f,.18f,.96f,1f),.96f,
                HandCue.Grip.Bottle,radial,.016f,_root.up);
            Support = new HandCue(_piece.position + Vector3.up * .010f - outside * .010f,
                Gate(t,.20f,.34f,.92f,1f),.84f,HandCue.Grip.Pinch,-outside,.013f);
            PlaceAuthored();
            if (UseAuthoredGrip) TonicGrips(t,outside,radial);
            Look -= 22f * Gate(t,.48f,.60f,.71f,.86f);
            _face?.SetItem(_tip.position,.51f * Gate(t,.45f,.61f,.70f,.83f));
        }

        private void MakeEffects(TableView table)
        {
            _spark = MakeFlame("ItemPreviewFlame");
            _bounce = MakeLight("ItemPreviewSpark");
            if (Current == Item.MatchBox)
                _candleGlow = MakeLight("ItemPreviewCandleGlow");
            else
            {
                _ember = MakeFlame("ItemPreviewEmber");
                _smoke = table.CreateSmoke(transform,"ItemPreviewSmoke");
                var main = _smoke.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(.48f,.77f);
                main.startSize = new ParticleSystem.MinMaxCurve(.020f,.034f);
                main.maxParticles = 16;
                if (_consuming && LastGamble.Game.LaunchOptions.CurrentStage) PrepareTrail();
                _smoke.Play();
            }
        }

        private Transform MakeFlame(string objectName)
        {
            Transform visual = Instantiate(_candle.FlameVisual,transform);
            visual.name = objectName;
            visual.gameObject.SetActive(false);
            return visual;
        }

        private Light MakeLight(string objectName)
        {
            var visual = new GameObject(objectName);
            visual.transform.SetParent(transform,false);
            var light = visual.AddComponent<Light>();
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.color = new Color(1f,.58f,.29f);
            light.range = .29f;
            visual.SetActive(false);
            return light;
        }

        private void Spark(Vector3 at, bool visible, float size)
        {
            float flicker = 1f + .11f * Mathf.Sin(Elapsed * 38f);
            PlaceVisual(_spark,at + Vector3.up * .006f,visible,size * flicker);
            _bounce.transform.position = at + Vector3.up * .012f;
            _bounce.intensity = (Current == Item.CigaretteSet ? .038f : .085f) * flicker;
            _bounce.gameObject.SetActive(visible);
        }

        private static void PlaceVisual(Transform visual, Vector3 at, bool visible, float size)
        {
            visual.position = at;
            visual.localScale = new Vector3(.013f,.026f,.013f) * size;
            visual.gameObject.SetActive(visible);
        }

        private void Emit(Vector3 at, int amount)
        {
            var particle = new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true };
            _smoke.Emit(particle,amount);
        }
    }
}

