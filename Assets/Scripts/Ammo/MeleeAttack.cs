using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Backup melee: a rifle-butt bash with the weapon in hand.
/// Press V at any time, or pull the trigger when the gun is completely out of ammo.
/// </summary>
public class MeleeAttack : MonoBehaviour
{
    public static MeleeAttack Instance { get; private set; }

    [SerializeField, Min(1)] private int damage = 34;
    [SerializeField, Min(0.1f)] private float range = 2.2f;
    [SerializeField, Min(0.1f)] private float radius = 0.9f;
    [SerializeField, Min(0.1f)] private float cooldown = 0.6f;
    [SerializeField, Min(0.05f)] private float swingDuration = 0.32f;
    [SerializeField, Range(0f, 1f)] private float hitMoment = 0.4f;
    [SerializeField] private Key meleeKey = Key.V;
    [SerializeField] private Transform viewCamera;
    [SerializeField] private AudioSource audioSource;

    /// <summary>Raised on every swing; the bool says whether a zombie was hit.</summary>
    public static event System.Action<bool> Swung;

    private float nextAttackTime;
    private float swingStart = -1f;
    private bool hitApplied;
    private Transform swingTarget;
    private Vector3 basePosition;
    private Quaternion baseRotation;
    private readonly Collider[] overlap = new Collider[32];

    public bool IsSwinging => swingStart >= 0f;

    private void Awake()
    {
        Instance = this;
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (viewCamera == null)
        {
            CameraController controller = FindFirstObjectByType<CameraController>();
            if (controller != null)
            {
                viewCamera = controller.transform;
            }
            else
            {
                Camera cam = GetComponentInChildren<Camera>();
                viewCamera = cam != null ? cam.transform : transform;
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        InputAction meleeAction = GameInput.Enabled("Melee");
        bool pressed = meleeAction != null
            ? meleeAction.WasPressedThisFrame()
            : Keyboard.current != null && Keyboard.current[meleeKey].wasPressedThisFrame;
        if (pressed)
        {
            TryAttack();
        }
    }

    public bool TryAttack()
    {
        if (Time.time < nextAttackTime || Time.timeScale <= 0f || PauseMenu.IsPaused)
        {
            return false;
        }

        if (GameManager.instance != null && GameManager.instance.IsGameOver)
        {
            return false;
        }

        ShootingController weapon = ShootingController.Active;
        if (weapon != null && weapon.IsReloading)
        {
            return false;
        }

        RestoreWeapon();
        nextAttackTime = Time.time + cooldown;
        swingStart = Time.time;
        hitApplied = false;
        swingTarget = weapon != null ? weapon.transform : null;
        if (swingTarget != null)
        {
            basePosition = swingTarget.localPosition;
            baseRotation = swingTarget.localRotation;
        }

        if (audioSource != null)
        {
            audioSource.PlayOneShot(ProceduralSfx.Swing, 0.8f);
        }

        return true;
    }

    private void LateUpdate()
    {
        if (swingStart < 0f)
        {
            return;
        }

        float t = (Time.time - swingStart) / swingDuration;
        if (!hitApplied && t >= hitMoment)
        {
            hitApplied = true;
            ApplyHit();
        }

        if (t >= 1f)
        {
            RestoreWeapon();
            swingStart = -1f;
            return;
        }

        if (swingTarget != null)
        {
            // Quick jab forward with the stock, then pull back.
            float k = t < hitMoment
                ? Mathf.SmoothStep(0f, 1f, t / hitMoment)
                : 1f - Mathf.SmoothStep(0f, 1f, (t - hitMoment) / (1f - hitMoment));
            swingTarget.localPosition = basePosition + new Vector3(-0.08f, -0.05f, 0.35f) * k;
            swingTarget.localRotation = baseRotation * Quaternion.Euler(-28f * k, -18f * k, 32f * k);
        }
    }

    private void RestoreWeapon()
    {
        if (swingTarget != null && swingStart >= 0f)
        {
            swingTarget.localPosition = basePosition;
            swingTarget.localRotation = baseRotation;
        }

        swingTarget = null;
    }

    private void OnDisable()
    {
        RestoreWeapon();
        swingStart = -1f;
    }

    private void ApplyHit()
    {
        Vector3 origin = viewCamera.position;
        Vector3 forward = viewCamera.forward;
        Vector3 centre = origin + forward * (range * 0.55f);
        int count = Physics.OverlapSphereNonAlloc(centre, Mathf.Max(radius, range * 0.5f), overlap, ~0, QueryTriggerInteraction.Ignore);

        Component best = null;
        Vector3 bestPoint = Vector3.zero;
        float bestScore = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Collider col = overlap[i];
            Component zombie = col.GetComponentInParent<ZombieAI>();
            if (zombie == null)
            {
                zombie = col.GetComponentInParent<WaypointZombieAI>();
            }

            if (zombie == null)
            {
                continue;
            }

            Vector3 point = col.ClosestPoint(origin);
            Vector3 to = point - origin;
            float distance = to.magnitude;
            if (distance > range + 0.3f)
            {
                continue;
            }

            // Prefer whatever is closest to the crosshair.
            float angle = distance > 0.01f ? Vector3.Angle(forward, to) : 0f;
            if (angle > 70f)
            {
                continue;
            }

            float score = distance + angle * 0.03f;
            if (score < bestScore)
            {
                bestScore = score;
                best = zombie;
                bestPoint = point;
            }
        }

        bool landed = false;
        ZombieAI groundZombie = best as ZombieAI;
        WaypointZombieAI waypointZombie = best as WaypointZombieAI;
        if (groundZombie != null && groundZombie.health > 0)
        {
            groundZombie.TakeDamage(damage);
            landed = true;
        }
        else if (waypointZombie != null && waypointZombie.health > 0)
        {
            waypointZombie.TakeDamage(damage);
            landed = true;
        }

        if (landed)
        {
            if (audioSource != null)
            {
                audioSource.PlayOneShot(ProceduralSfx.Hit, 1f);
            }

            ShootingController weapon = ShootingController.Active;
            if (weapon != null && weapon.bloodEffect != null)
            {
                // The gun's blood burst is sized for range; shrink it for a hit right in the face.
                ParticleSystem blood = Instantiate(weapon.bloodEffect, bestPoint + forward * 0.25f, Quaternion.LookRotation(-forward));
                blood.transform.localScale = Vector3.one * 0.3f;
                foreach (ParticleSystem part in blood.GetComponentsInChildren<ParticleSystem>())
                {
                    ParticleSystem.MainModule main = part.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }

                Destroy(blood.gameObject, blood.main.duration);
            }
        }

        Swung?.Invoke(landed);
    }
}
