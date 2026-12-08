using UnityEngine;

namespace OctoHook
{
    public sealed class OctoPlayer : MonoBehaviour
    {
        public Rigidbody2D body;
        public DistanceJoint2D joint;
        public Transform art;
        public Tentacle tentacle;
        public OctoPose poses;
        public Camera view;
        public HookAnchor[] anchors;
        public OctoGame game;
        [Min(0)] public float reach = 4.75f;
        [Min(0)] public float firstSwingSpeed = 3.2f;
        [Min(0)] public float swingAssist = 3.7f;
        [Min(0)] public float maxSpeed = 12;
        public float fallBelow = -6.25f;
        public float rightEdge = 5.1f;
        public Transform[] eyeHighlights = System.Array.Empty<Transform>();
        public float releasedAnchorBias = 3.8f;
        [SerializeField] OctoPhysicsProfile physicsProfile;
        public OctoPhysicsProfile PhysicsProfile => physicsProfile;
        public bool ManualSimulation { get; set; }
        /// <summary>Endless-mode feel (release boost, rope pull). Null keeps validated campaign physics unchanged.</summary>
        public Production.SwingFeel Feel { get; set; }
        float boostCapUntil = float.NegativeInfinity, boostCap;
        public Rect PlayableBounds { get; private set; }
        bool useLevelBounds;
        float motorAge;
        float lastReleasedAt = float.NegativeInfinity;
        HookAnchor lastReleased;
        public void ConfigurePhysics(OctoPhysicsProfile profile, Rect bounds)
        {
            physicsProfile = profile;
            PlayableBounds = bounds;
            useLevelBounds = true;
            if (profile != null)
            {
                reach = profile.HookReach;
                firstSwingSpeed = profile.FirstImpulse;
                maxSpeed = profile.SafetySpeed;
                body.gravityScale = profile.GravityScale;
            }
            solids = new ContactFilter2D { useTriggers = false };
            joint.enabled = false;
            joint.connectedBody = null;
            joint.maxDistanceOnly = true;
            joint.autoConfigureDistance = false;
            joint.autoConfigureConnectedAnchor = false;
            Attached = Highlighted = lastReleased = null;
            firstSwing = true;
            motorAge = stoppedTime = squash = stretch = 0;
            lastReleasedAt = boostCapUntil = float.NegativeInfinity;
            diving = false;
            poseUntil = 0;
            body.simulated = true;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0;
        }
Vector3[] eyeStart;
        float stretch;
        float settledLength;
        float poseUntil;
        OctoPose.Pose reaction;
        bool diving;
        Vector2 diveToward;
        Production.PlayerBridge productionBridge;

        public void BindProduction(Production.PlayerBridge bridge) => productionBridge = bridge;

        public bool AcceptsInput => productionBridge != null ? productionBridge.InputAllowed : game != null && game.Playing;
        void Fall()
        {
            if (productionBridge != null)
                productionBridge.NotifyDeath();
            else
                game?.Fall();
        }
        public HookAnchor Attached { get; private set; }
        public HookAnchor Highlighted { get; private set; }

        readonly RaycastHit2D[] lineHits = new RaycastHit2D[4];
        ContactFilter2D solids;
        bool firstSwing = true;
        float squash;
        float stoppedTime;

        void Awake()
        {
            solids = new ContactFilter2D { useTriggers = false };
            joint.enabled = false;
            eyeStart = new Vector3[eyeHighlights.Length];
            for (int i = 0; i < eyeStart.Length; i++)
                eyeStart[i] = eyeHighlights[i].localPosition;
        }

        void Update()
        {
            Highlighted = AcceptsInput ? Attached != null ? Attached : SelectAnchor() : null;
            foreach (var anchor in anchors)
                if (anchor != null && anchor.isActiveAndEnabled)
                    anchor.Highlight(anchor == Highlighted);

            if (AcceptsInput && productionBridge == null && !useLevelBounds && (body.position.y < fallBelow || body.position.x < -5.1f || body.position.x > rightEdge))
                Fall();
}

        void FixedUpdate()
        {
            if (!ManualSimulation) PhysicsStep(Time.fixedDeltaTime);
        }

        public void PhysicsStep(float dt)
        {
            if (!AcceptsInput) return;
            motorAge += dt;
            RefreshTarget();
            bool stranded = !firstSwing && Attached == null && body.linearVelocity.sqrMagnitude < .09f
                && SelectAnchor() == null;
            stoppedTime = stranded ? stoppedTime + dt : 0f;
            float grace = physicsProfile != null ? physicsProfile.StrandedGrace : .7f;
            if (stoppedTime >= grace)
            {
                Fall();
                return;
            }
            if (Attached != null && !Attached.isActiveAndEnabled) Detach(false);
            if (Attached != null)
            {
                if (Feel != null && Feel.reelInSpeed > 0)
                {
                    // A long grab slowly pulls Octo in, so far hooks feel like a tug rather than a limp rope.
                    float pullTo = reach * Feel.reelInFraction;
                    if (joint.distance > pullTo)
                        joint.distance = Mathf.MoveTowards(joint.distance, pullTo, dt * Feel.reelInSpeed);
                }
                Vector2 radial = (body.position - Attached.Point).normalized;
                Vector2 tangent = new(-radial.y, radial.x);
                Vector2 pivotVelocity = Attached.movingBody != null
                    ? Attached.movingBody.GetPointVelocity(Attached.Point) : Vector2.zero;
                float tangentialSpeed = Vector2.Dot(body.linearVelocity - pivotVelocity, tangent);
                if (physicsProfile != null)
                {
                    // Help the forward/downward half of the arc, never pump a backwards swing.
                    float weight = Mathf.Clamp01(-radial.x * 2f) * Mathf.Clamp01(-radial.y * 2f);
                    float speedWeight = Mathf.Clamp01(1f - Mathf.Max(0, tangentialSpeed) / physicsProfile.AssistedSpeed);
                    if (tangentialSpeed >= 0)
                        body.AddForce(physicsProfile.Assistance * weight * speedWeight * tangent * body.mass);
                }
                else
                {
                    // Legacy scenes retain their authored tuning until the new campaign is approved.
                    joint.distance = Mathf.MoveTowards(joint.distance, settledLength, dt * 1.15f);
                    float arcWeight = 1f - Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(.69f, 1.37f, body.position.x - Attached.Point.x));
                    float speedWeight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6.3f, 7.45f, tangentialSpeed));
                    body.AddForce(swingAssist * arcWeight * speedWeight * tangent * body.mass);
                }
            }
            float speedCap = motorAge < boostCapUntil ? Mathf.Max(maxSpeed, boostCap) : maxSpeed;
            if (body.linearVelocity.sqrMagnitude > speedCap * speedCap)
                body.linearVelocity = body.linearVelocity.normalized * speedCap;
            if (productionBridge == null && useLevelBounds && !PlayableBounds.Contains(body.position)) Fall();
        }

        public void RefreshTarget()
        {
            Highlighted = AcceptsInput ? Attached != null ? Attached : SelectAnchor() : null;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            squash = Mathf.MoveTowards(squash, 0, dt * 1.8f);
            float idle = Mathf.Sin(Time.time * 4) * .025f;
            stretch = Mathf.MoveTowards(stretch, 0, dt * 1.3f);
            art.localScale = new Vector3(1 + squash + idle - stretch * .5f, 1 - squash + idle + stretch, 1);
            var gaze = Highlighted == null ? new Vector2(.02f, 0) :
                (Highlighted.Point - body.position).normalized * .037f;
            gaze = art.InverseTransformDirection(gaze);
            for (int i = 0; i < eyeStart.Length; i++)
                eyeHighlights[i].localPosition = Vector3.Lerp(eyeHighlights[i].localPosition,
                    eyeStart[i] + (Vector3)gaze, dt * 15);
            if (diving)
                art.localPosition = Vector3.Lerp(art.localPosition, diveToward, dt * 12);
            var velocity = body.linearVelocity;
            float angle = Mathf.Clamp(velocity.y * 4.8f - velocity.x * 1.4f, -30f, 28f);
            Vector2 root = new(.3f, -.22f);
            if (Attached != null)
            {
                Vector2 tension = Attached.Point - body.position;
                float lean = Vector2.SignedAngle(new Vector2(1, .52f), tension);
                angle = Mathf.Clamp(lean, -35f, 96f);
                root = poses != null ? poses.gripArm : root;
            }
            art.localRotation = Quaternion.Slerp(art.localRotation, Quaternion.Euler(0, 0, angle), 1 - Mathf.Exp(-dt * 16f));
            if (poses != null)
            {
                var pose = OctoPose.Pose.Idle;
                if (diving)
                    pose = OctoPose.Pose.Cheer;
                else if (Attached != null)
                    pose = OctoPose.Pose.Grip;
                else if (Time.time < poseUntil)
                    pose = reaction;
                else if (velocity.sqrMagnitude > 1.25f)
                    pose = OctoPose.Pose.Flight;
                poses.Show(pose);
            }
            tentacle.Draw(art.TransformPoint(root), Attached, velocity);
        }

        public void Attach() => TryAttach();

        public bool TryAttach()
        {
            if (!AcceptsInput || Attached != null)
                return false;

            var anchor = Highlighted;
            if (anchor == null || !IsReachable(anchor))
                anchor = SelectAnchor();
            if (anchor == null)
                return false;

            var point = anchor.Point;
            joint.connectedBody = anchor.movingBody;
            joint.connectedAnchor = anchor.movingBody != null
                ? (Vector2)anchor.movingBody.transform.InverseTransformPoint(point) : point;
            settledLength = Vector2.Distance(body.position, point);
            joint.distance = physicsProfile != null ? settledLength : settledLength + .035f;
            joint.enabled = true;
            Attached = anchor;
            stretch = .20f;
            anchor.GetComponentInParent<MovingLadle>()?.Tug();
            if (firstSwing || (physicsProfile == null && body.linearVelocity.sqrMagnitude < .45f))
            {
                Vector2 radial = (body.position - point).normalized;
                Vector2 tangent = new(-radial.y, radial.x);
                Vector2 impulse = physicsProfile != null ? tangent * firstSwingSpeed : new Vector2(firstSwingSpeed, .9f);
                body.AddForce(impulse * body.mass, ForceMode2D.Impulse);
                firstSwing = false;
            }
            if (productionBridge != null) productionBridge.NotifyLatch(anchor.transform);
            else game?.Cue(OctoGame.Sound.Hook);
            return true;
        }

        /// <summary>Player let go: eligible for the release boost.</summary>
        public void Release() => Detach(true);

        void Detach(bool voluntary)
        {
            if (Attached == null && !joint.enabled)
                return;
            float boost = voluntary ? ApplyReleaseBoost() : 0f;
            lastReleased = Attached;
            lastReleasedAt = motorAge;
            Attached = null;
            joint.enabled = false;
            joint.connectedBody = null;
React(OctoPose.Pose.Launch, .105f);
            if (productionBridge != null)
            {
                productionBridge.NotifyRelease();
                if (boost > 0) productionBridge.NotifyReleaseBoost(boost);
            }
            else game?.Released();
        }

        /// <summary>
        /// Letting go on the rising, forward part of the arc adds 10–20% speed (best near the ideal angle).
        /// Returns the timing quality (0 = no boost).
        /// </summary>
        float ApplyReleaseBoost()
        {
            if (Feel == null || Attached == null || productionBridge == null || !AcceptsInput) return 0f;
            Vector2 velocity = body.linearVelocity;
            float speed = velocity.magnitude;
            if (velocity.x <= 0 || velocity.y <= 0 || speed < Feel.minBoostSpeed || body.position.x <= Attached.Point.x)
                return 0f;
            float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            float quality = 1f - Mathf.Abs(angle - Feel.idealReleaseAngle) / Mathf.Max(1f, Feel.angleTolerance);
            if (quality <= 0) return 0f;
            float factor = Mathf.Lerp(Feel.minBoost, Feel.maxBoost, quality);
            boostCap = Mathf.Min(speed * factor, maxSpeed * Feel.boostSpeedCapScale);
            boostCapUntil = motorAge + Feel.boostCapSeconds;
            body.linearVelocity = velocity / speed * Mathf.Max(speed, boostCap);
            return Mathf.Max(.01f, quality);
        }

        public void Launch(Vector2 velocity)
        {
            Detach(false);
            body.linearVelocity = velocity;
            Impact(.22f);
            React(OctoPose.Pose.Launch, .15f);
        }

        public void Impact(float amount) => squash = amount;

        public void Dive(Vector2 water)
        {
            diving = true;
            diveToward = new Vector2(Mathf.Clamp(water.x - body.position.x, -.5f, .5f),
                Mathf.Clamp(water.y - body.position.y, -.58f, -.22f));
            Impact(.27f);
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.relativeVelocity.sqrMagnitude > 5)
            {
                Impact(.19f);
                React(OctoPose.Pose.Land, .14f);
            }
        }

        void React(OctoPose.Pose pose, float duration)
        {
            reaction = pose;
            poseUntil = Time.time + duration;
        }

        HookAnchor SelectAnchor()
        {
            HookAnchor best = null;
            float bestScore = float.NegativeInfinity;
            foreach (var anchor in anchors)
            {
                if (anchor == null || !IsReachable(anchor))
                    continue;

                Vector2 delta = anchor.Point - body.position;
                float score = -delta.magnitude + (delta.x >= -.25f ? 2.4f : 0) + delta.y * .16f;
                if (anchor == lastReleased && (physicsProfile == null || motorAge - lastReleasedAt < physicsProfile.ReleasedAnchorCooldown))
                    score -= releasedAnchorBias;
                if (physicsProfile != null && anchor == Highlighted)
                    score += physicsProfile.SelectionHysteresis;
                if (score > bestScore)
                {
                    best = anchor;
bestScore = score;
                }
            }
            return best;
        }

        bool IsReachable(HookAnchor anchor)
        {
            if (productionBridge != null && !productionBridge.CanLatch(anchor.transform))
                return false;
            Vector2 delta = anchor.Point - body.position;
            if (!anchor.isActiveAndEnabled || body.position.x < anchor.activeAfterX || body.position.y < anchor.activeAboveY || delta.sqrMagnitude > reach * reach || delta.y < -.35f)
                return false;
            if (view == null) return false;
            var viewport = view.WorldToViewportPoint(anchor.Point);
            if (viewport.x < .03f || viewport.x > .97f || viewport.y < .05f || viewport.y > .90f)
                return false;
            int count = UnityEngine.PhysicsSceneExtensions2D.GetPhysicsScene2D(gameObject.scene)
                .Raycast(body.position, delta.normalized, delta.magnitude, solids, lineHits);
            for (int i = 0; i < count; i++)
                if (lineHits[i].rigidbody != body && (anchor.movingBody == null || lineHits[i].rigidbody != anchor.movingBody))
                    return false;
return true;
        }
    }
}
