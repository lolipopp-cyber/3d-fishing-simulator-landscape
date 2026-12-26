using UnityEngine;

namespace FishingSim
{
    /// <summary>The fisherman on foot. A ground probe keeps him off the water, so the pier needs no invisible walls.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerWalker : MonoBehaviour
    {
        public Animator animator;
        public RodRig rod;
        [HideInInspector] public Vector2 input;     // x right, y forward, relative to the camera
        public bool Aboard { get; private set; }

        CharacterController cc;
        float yaw, fall, stride, speed;
        string clip = "";
        const float Run = 3.6f, ClipSpeed = 1.6f;

        void Awake() { cc = GetComponent<CharacterController>(); }

        public void Play(string name, float fade = .25f, float rate = 1)
        {
            animator.speed = rate;
            if (clip == name) return;
            clip = name;
            animator.CrossFadeInFixedTime(name, fade);
        }

        /// <summary>Restarts the current clip after the animator object was disabled.</summary>
        public void Refresh() { var c = clip; clip = ""; Play(c == "" ? "Stand" : c, 0); }

        public void PutAboard(Transform boat, Vector3 local, float localYaw = 0)
        {
            cc.enabled = false;
            Aboard = true;
            transform.SetParent(boat, false);
            transform.localPosition = local;
            transform.localRotation = Quaternion.Euler(0, localYaw, 0);
            speed = 0;
            input = Vector2.zero;
        }

        public void PutAshore(Vector3 p, float heading)
        {
            cc.enabled = false;         // an active controller would undo the teleport
            transform.SetParent(null, false);
            transform.SetPositionAndRotation(p, Quaternion.Euler(0, heading, 0));
            yaw = heading;
            fall = 0;
            Aboard = false;
            cc.enabled = true;
            rod.Show(false);
            Play("Stand", .1f);
        }

        /// <summary>True when there is dry ground at this point within reach of a step.</summary>
        bool Dry(Vector3 p, out RaycastHit hit) => Physics.Raycast(new Vector3(p.x, transform.position.y + 1.1f, p.z), Vector3.down, out hit, 3.2f, 1, QueryTriggerInteraction.Ignore)
            && hit.point.y > .30f && Mathf.Abs(p.x + 2) < 60 && p.z > -62;

        void Update()
        {
            if (Aboard) return;
            float dt = Time.deltaTime;
            var move = Quaternion.Euler(0, CameraRig.Instance.Yaw, 0) * new Vector3(input.x, 0, input.y);
            float want = Mathf.Clamp01(move.magnitude) * Run;
            speed = Mathf.MoveTowards(speed, want, dt * 14);
            var dir = move.sqrMagnitude > .001f ? move.normalized : transform.forward;
            var step = dir * speed;
            const float look = .42f;
            RaycastHit ground = default;
            if (speed > .05f && !Dry(transform.position + dir * look, out ground))
            {
                // slide along the edge when one axis is still safe
                var sx = new Vector3(Mathf.Sign(step.x), 0, 0);
                var sz = new Vector3(0, 0, Mathf.Sign(step.z));
                if (Mathf.Abs(step.x) > .4f && Dry(transform.position + sx * look, out ground)) step = new Vector3(step.x, 0, 0);
                else if (Mathf.Abs(step.z) > .4f && Dry(transform.position + sz * look, out ground)) step = new Vector3(0, 0, step.z);
                else step = Vector3.zero;
            }
            if (move.sqrMagnitude > .001f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, dt * 640);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            fall = cc.isGrounded ? -2 : fall - 18 * dt;
            var before = transform.position;
            cc.Move((step + Vector3.up * fall) * dt);
            if (transform.position.y < -.5f) PutAshore(new Vector3(-2.5f, .85f, -2), 180);        // safety net
            var real = transform.position - before;
            real.y = 0;
            float v = dt > 0 ? real.magnitude / dt : 0;
            if (v > .25f) Play("Walk", .18f, Mathf.Clamp(v / ClipSpeed, .6f, 2.2f)); else Play("Stand", .22f);
            stride += v * dt;
            if (stride < 1.05f) return;
            stride = 0;
            bool wood = transform.position.z > -19 && transform.position.x > -3.8f && transform.position.x < -1.3f;
            AudioHub.Instance.Play((wood ? "step_wood" : "step_stone") + Random.Range(0, 3), .45f);
        }
    }
}
