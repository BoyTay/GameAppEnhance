using UnityEngine;

namespace ZombieMenu
{
    /// <summary>
    /// A background zombie for the main menu. Plays a random animation state, and when a
    /// non-looping clip ends, picks another one (idle, scream, scratch...).
    /// Optionally shambles forward and starts over when it has walked far enough.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class MenuZombieActor : MonoBehaviour
    {
        public string[] states = { "Idle" };
        public float crossFade = 0.35f;
        [Range(0.5f, 1.5f)] public float speedMin = 0.85f;
        [Range(0.5f, 1.5f)] public float speedMax = 1.05f;

        [Header("Walking")]
        public bool walkForward;
        public float walkSpeed = 0.9f;
        public float walkDistance = 18f;

        Animator animator;
        Vector3 startPos;
        int current = -1;

        void Awake()
        {
            animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            startPos = transform.position;
        }

        void Start()
        {
            PlayNext(0f, Random.value);
        }

        void Update()
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            if (!animator.IsInTransition(0) && !info.loop && info.normalizedTime >= 0.97f)
                PlayNext(crossFade, 0f);

            if (walkForward)
            {
                Vector3 fwd = transform.forward;
                fwd.y = 0f;
                transform.position += fwd.normalized * walkSpeed * Time.deltaTime;
                if (Vector3.Distance(transform.position, startPos) >= walkDistance)
                    transform.position = startPos;
            }
        }

        void PlayNext(float fade, float startTime)
        {
            if (states == null || states.Length == 0) return;
            int next = Random.Range(0, states.Length);
            animator.speed = Random.Range(speedMin, speedMax);
            if (next == current || fade <= 0f)
                animator.Play(states[next], 0, startTime);
            else
                animator.CrossFadeInFixedTime(states[next], fade, 0, 0f);
            current = next;
        }
    }
}
