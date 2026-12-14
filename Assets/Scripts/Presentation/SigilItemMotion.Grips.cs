using UnityEngine;

namespace LastGamble.Presentation
{
    internal sealed partial class SigilItemMotion
    {
        internal readonly struct GripContacts
        {
            internal readonly bool Bound;
            internal readonly Vector3 Thumb, Index, Middle, Ring, Little;

            internal GripContacts(Vector3 thumb,Vector3 index,Vector3 middle,Vector3 ring,Vector3 little)
            {
                Bound = true;
                (Thumb,Index,Middle,Ring,Little) = (thumb,index,middle,ring,little);
            }
        }

        private bool PoseSheet => UseAuthoredGrip && LastGamble.Game.LaunchOptions.CurrentStage;
        private Vector3 BodyCenter => _root.TransformPoint(_gripBounds.center);
        private Bounds _gripBounds;
        private bool _hasGripBounds;

        private void BindGripSurface()
        {
            string name = Current switch
            {
                Item.CigaretteSet => "PackBody",
                Item.MatchBox => "OuterSleeve",
                _ => "AmberGlass"
            };
            Transform body = Find(_root,name);
            _hasGripBounds = false;
            if (body == null) return;

            foreach (var skin in body.GetComponentsInChildren<MeshRenderer>(true))
            {
                Bounds item = skin.localBounds;
                Matrix4x4 frame = _root.worldToLocalMatrix * skin.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = frame.MultiplyPoint3x4(item.center + Vector3.Scale(item.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1,(corner & 2) == 0 ? -1 : 1,(corner & 4) == 0 ? -1 : 1)));
                    if (_hasGripBounds) _gripBounds.Encapsulate(point);
                    else
                    {
                        _gripBounds = new Bounds(point,Vector3.zero);
                        _hasGripBounds = true;
                    }
                }
            }
        }

        private (Vector3 point, Vector3 normal) BoxSide(Vector3 outside, Vector3 fallback, float height)
        {
            if (!_hasGripBounds) return (fallback,outside);
            Vector3 direction = Quaternion.Inverse(_work.rotation) * outside;
            Vector3 face = Mathf.Abs(direction.x) > Mathf.Abs(direction.z)
                ? Vector3.right * Mathf.Sign(direction.x) : Vector3.forward * Mathf.Sign(direction.z);
            Vector3 local = _gripBounds.center + Vector3.Scale(_gripBounds.extents,face);
            local.y = Mathf.Lerp(_gripBounds.min.y,_gripBounds.max.y,height);
            return (_root.TransformPoint(local),_root.TransformDirection(face));
        }

        private GripContacts BoxContacts(Vector3 point, Vector3 face, Vector3 reach, bool flat)
        {
            if (!_hasGripBounds) return default;
            Vector3 edge = Vector3.ProjectOnPlane(reach,face).normalized;
            Vector3 across = Vector3.Cross(face,edge).normalized;
            Vector3 localEdge = _root.InverseTransformDirection(edge);
            Vector3 localFace = _root.InverseTransformDirection(face);
            localEdge = new Vector3(Mathf.Abs(localEdge.x),Mathf.Abs(localEdge.y),Mathf.Abs(localEdge.z));
            localFace = new Vector3(Mathf.Abs(localFace.x),Mathf.Abs(localFace.y),Mathf.Abs(localFace.z));
            float depth = Vector3.Dot(localFace,_gripBounds.size);
            float length = Vector3.Dot(localEdge,_gripBounds.extents);
            Vector3 end = point + edge * (length * .83f) - face * depth * .54f;
            Vector3 thumb = point - edge * (.34f * length) + across * (flat ? -.027f : -.021f);
            return new GripContacts(thumb,end - across*.015f,end - across*.004f,
                end + across*.007f,end + across*.017f - edge*.006f);
        }

        private void CigaretteGrips(float t, Vector3 outside, Vector3 pinch, Vector3 lighter, float transfer)
        {
            var pack = BoxSide(-outside,Support.Point,.46f);
            float packOpen = Gate(t,.035f,.173f,.951f,1f);
            float packHold = Gate(t,.10f,.179f,.939f,.992f);
            Vector3 along = Vector3.ProjectOnPlane(Vector3.forward * _away + _root.up * .46f,pack.normal).normalized;
            Support = new HandCue(pack.point,pack.normal,along,packOpen,packHold,
                SigilGripKey.Pack,SigilGripKey.Pack,0f,contacts:BoxContacts(pack.point,pack.normal,along,false));

            if (PoseSheet)
            {
                var directionOut = _root.right * Mathf.Sign(Vector3.Dot(_root.right,-outside));
                var depth = _root.forward * Mathf.Sign(Vector3.Dot(_root.forward,Vector3.forward*_away));
                Support = new HandCue(_hasGripBounds ? BodyCenter : _root.position+_root.up*.034f,
                    directionOut,depth,Gate(t,.025f,.165f,.961f,1f),Gate(t,.09f,.175f,.96f,.995f),
                    SigilGripKey.Pack,SigilGripKey.Pack,0);
                pinch -= outside*.004f;
                if (_consuming)
                {
                    // Align with the exposed end instead of centring the whole hand on the filter.
                    var stem=(_tip.position-_filter.bounds.center).normalized;
                    pinch+=stem*.009f+outside*.006f;
                }
                lighter = _other.position + _other.up*.021f + outside*.008f;
            }
            float useCigarette = Mathf.Max(Gate(t,.235f,.318f,.50f,.555f),Gate(t,.837f,.883f,.952f,.988f));
            float useLighter = Gate(t,.524f,.588f,.818f,.870f);
            float fingers = Mathf.Lerp(1f,.53f,transfer);
            Vector3 point = Vector3.Lerp(pinch,lighter - outside * .008f,transfer)
                + Vector3.up * (.028f * 4f * transfer * (1f - transfer));
            Vector3 direction = Vector3.Slerp(Vector3.forward * _away,Vector3.up * .48f + Vector3.forward * (.69f * _away),transfer);
            Main = new HandCue(point,outside,direction,Gate(t,.156f,.318f,.957f,1f),Mathf.Max(useCigarette,useLighter),
                SigilGripKey.Filter,SigilGripKey.Lighter,transfer,fingers,Mathf.Lerp(.0045f,.012f,transfer));
        }

        private void MatchGrips(float t, Vector3 outside, Vector3 drawer, Vector3 stem, float matchGrip)
        {
            var box = BoxSide(-outside,Support.Point,.51f);
            Vector3 normal = (box.normal - _root.up * .62f).normalized;
            Vector3 pointUnder = box.point - _root.up * .009f - box.normal * .005f;
            Vector3 axis = Vector3.ProjectOnPlane(Vector3.forward * _away + _root.up * .10f,normal).normalized;
            Support = new HandCue(pointUnder,normal,axis,
                Gate(t,.032f,.174f,.941f,1f),Gate(t,.105f,.181f,.932f,.992f),
                SigilGripKey.Box,SigilGripKey.Box,0,contacts:BoxContacts(box.point,box.normal,axis,true));
            Vector3 point = Vector3.Lerp(drawer,stem,matchGrip);
            Vector3 toward = Vector3.Slerp(_root.forward + _root.up * .24f,
                Vector3.forward * _away + Vector3.up * .24f,matchGrip);
            if (PoseSheet)
            {
                // Hold the case on the opposite side of the drawer, following its rigid frame.
                var edge = _root.right * Mathf.Sign(Vector3.Dot(_root.right,-outside));
                var away = Vector3.forward*_away;
                var depth = _root.forward * Mathf.Sign(Vector3.Dot(_root.forward,away));
                var cradle = (edge*.74f-_root.up*.67f).normalized;
                var center = _hasGripBounds ? BodyCenter : _root.position+_root.up*.015f;
                Support = new HandCue(center+edge*(_consuming ? .012f : .020f),cradle,depth,Gate(t,.024f,.165f,.96f,1f),
                    Gate(t,.10f,.18f,.96f,.996f),SigilGripKey.Box,SigilGripKey.Box,0);
                point -= outside*.004f*matchGrip;
                toward = Vector3.Slerp(depth + _root.up*.15f,away + Vector3.up*.22f,matchGrip);
            }
            Main = new HandCue(point,outside,toward,Gate(t,_consuming ? .207f : .132f,_consuming ? .33f : .235f,.952f,1f),
                Gate(t,.196f,.26f,.904f,.985f),SigilGripKey.Drawer,SigilGripKey.Match,matchGrip,1f,
                Mathf.Lerp(.012f,.0035f,matchGrip));
        }

        private void TonicGrips(float t, Vector3 outside, Vector3 radial)
        {
            Vector3 axis = _root.up;
            Vector3 center = _root.position + axis * .048f;
            Vector3 tangent = Vector3.Cross(axis,radial).normalized;
            if (PoseSheet) tangent = Vector3.Cross(radial,axis).normalized * _away;
            else if (Vector3.Dot(tangent,Vector3.forward * _away) < 0f) tangent = -tangent;
            Vector3 palm = center + radial * .029f;
            Vector3 wrap = tangent + axis * .21f;
            Vector3 rims = center + (tangent * .86f - radial * .51f) * .031f;
            var contact = new GripContacts(center + (radial * .66f - tangent * .75f)*.031f + axis*.021f,
                rims+axis*.021f,rims+axis*.008f,rims-axis*.006f,rims-axis*.018f);
            if (PoseSheet)
            {
                Main = new HandCue(center,radial,tangent,Gate(t,.02f,.166f,.96f,1f),Gate(t,.105f,.178f,.96f,.994f),
                    SigilGripKey.Bottle,SigilGripKey.Bottle,0f);
                Support = new HandCue(_piece.position+_piece.up*.011f,-outside,Vector3.forward*_away-Vector3.up*.24f,
                    Gate(t,.205f,.326f,.926f,1f),Gate(t,.26f,.34f,.921f,.972f),SigilGripKey.Cap,SigilGripKey.Cap,0f);
                return;
            }
            Main = new HandCue(palm,radial,wrap,Gate(t,.029f,.174f,.954f,1f),Gate(t,.105f,.178f,.931f,.991f),
                SigilGripKey.Bottle,SigilGripKey.Bottle,0f,contacts:contact);
            Vector3 cap = _piece.position + _piece.up * .011f - outside * .006f;
            Support = new HandCue(cap,-outside,Vector3.forward * _away - Vector3.up * .28f,
                Mathf.Max(Gate(t,.171f,.310f,.51f,.621f),Gate(t,.731f,.826f,.913f,1f)),
                Mathf.Max(Gate(t,.261f,.334f,.49f,.55f),Gate(t,.770f,.831f,.875f,.955f)),
                SigilGripKey.Cap,SigilGripKey.Cap,0f,1f,.015f);
        }
    }
}