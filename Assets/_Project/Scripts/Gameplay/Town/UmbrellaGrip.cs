using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Bends the right arm of a person so the hand really holds the umbrella. It works after the walking animation.</summary>
    public sealed class UmbrellaGrip : MonoBehaviour
    {
        static readonly Vector3 HandPlace = new Vector3(0.17f, 1.16f, 0.30f);
        static readonly Vector3 ElbowSide = new Vector3(0.55f, -1f, -0.35f);
        static readonly Vector3 KnuckleSide = new Vector3(-0.75f, 0f, 0.65f);
        const float FirstJoint = -52f;
        const float NextJoints = -68f;
        const float Tilt = 7f;

        [SerializeField] Transform body;
        [SerializeField] Transform upperArm;
        [SerializeField] Transform lowerArm;
        [SerializeField] Transform wrist;
        [SerializeField] Transform knuckle;
        [SerializeField] Transform thumb;
        [SerializeField, Tooltip("From the hand to the tip, one finger after the other.")] Transform[] fingers;
        [SerializeField] int jointsPerFinger = 3;

        Quaternion[] relaxed;

        public Vector3 Palm { get; private set; }

        public void Configure(Transform person, Transform upper, Transform lower, Transform hand, Transform middle, Transform thumbBase, Transform[] joints, int perFinger)
        {
            body = person;
            upperArm = upper;
            lowerArm = lower;
            wrist = hand;
            knuckle = middle;
            thumb = thumbBase;
            fingers = joints;
            jointsPerFinger = perFinger;
        }

        void Awake() => relaxed = System.Array.ConvertAll(fingers, finger => finger.localRotation);

        void LateUpdate() => Hold();

        public void Hold()
        {
            var target = body.TransformPoint(HandPlace);
            Reach(target);
            TurnHand();
            Close();
            var inward = -body.forward;
            Palm = wrist.position + (knuckle.position - wrist.position) * 1.02f + inward * 0.024f;
            transform.SetPositionAndRotation(Palm, body.rotation * Quaternion.Euler(Tilt, 0f, 0f));
        }

        /// <summary>Shoulder and elbow: two sticks of a known length that meet the target.</summary>
        void Reach(Vector3 target)
        {
            Vector3 shoulder = upperArm.position, elbow = lowerArm.position, hand = wrist.position;
            float upper = Vector3.Distance(shoulder, elbow), lower = Vector3.Distance(elbow, hand);
            var line = target - shoulder;
            float distance = Mathf.Clamp(line.magnitude, Mathf.Abs(upper - lower) + 0.01f, upper + lower - 0.005f);
            line.Normalize();
            float along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
            float aside = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            var side = Vector3.ProjectOnPlane(body.TransformDirection(ElbowSide), line).normalized;
            var bend = shoulder + line * along + side * aside;
            upperArm.rotation = Quaternion.FromToRotation(elbow - shoulder, bend - shoulder) * upperArm.rotation;
            lowerArm.rotation = Quaternion.FromToRotation(wrist.position - lowerArm.position, shoulder + line * distance - lowerArm.position) * lowerArm.rotation;
        }

        /// <summary>Knuckles across the handle and the thumb on top.</summary>
        void TurnHand()
        {
            var now = Quaternion.LookRotation(knuckle.position - wrist.position, thumb.position - wrist.position);
            var wanted = Quaternion.LookRotation(body.TransformDirection(KnuckleSide), body.up);
            wrist.rotation = wanted * Quaternion.Inverse(now) * wrist.rotation;
        }

        void Close()
        {
            for (int i = 0; i < fingers.Length; i++) fingers[i].localRotation = relaxed[i];
            for (int i = 0; i < fingers.Length; i++)
            {
                fingers[i].rotation = Quaternion.AngleAxis(i % jointsPerFinger == 0 ? FirstJoint : NextJoints, body.up) * fingers[i].rotation;
            }
        }
    }
}
