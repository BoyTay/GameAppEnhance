using UnityEngine;

/// <summary>
/// An ammo box lying on the ground. Walking over it refills the reserve of the
/// weapon in hand by a number of magazines, up to that weapon's carry limit.
/// </summary>
public class AmmoPickup : MonoBehaviour
{
    [SerializeField, Min(1)] private int magazines = 1;
    [SerializeField, Min(0.2f)] private float pickupRadius = 1.4f;
    [SerializeField] private Transform visual;
    [SerializeField, Min(0f)] private float bobHeight = 0.12f;
    [SerializeField, Min(0f)] private float spinSpeed = 70f;
    [Tooltip("Seconds before a dropped box disappears. 0 = never (boxes placed on the map).")]
    [SerializeField, Min(0f)] private float lifetime = 0f;

    /// <summary>Raised when a box is collected (rounds added) or refused because ammo is full (0).</summary>
    public static event System.Action<int> Collected;

    private static Transform player;
    private Vector3 visualBase;
    private float spawnTime;
    private float phase;
    private float nextFullNotice;

    public float Lifetime
    {
        get => lifetime;
        set => lifetime = value;
    }

    private void Awake()
    {
        spawnTime = Time.time;
        phase = Random.value * 10f;
        if (visual != null)
        {
            visualBase = visual.localPosition;
        }
    }

    private void Update()
    {
        if (visual != null)
        {
            float t = Time.time + phase;
            visual.localPosition = visualBase + Vector3.up * (Mathf.Sin(t * 2.4f) * bobHeight);
            visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        }

        if (lifetime > 0f)
        {
            float left = spawnTime + lifetime - Time.time;
            if (left <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            // Blink during the last few seconds so the player knows it is about to vanish.
            if (visual != null)
            {
                bool show = left > 4f || Mathf.Repeat(left * 4f, 1f) > 0.35f;
                if (visual.gameObject.activeSelf != show)
                {
                    visual.gameObject.SetActive(show);
                }
            }
        }

        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found == null)
            {
                return;
            }

            player = found.transform;
        }

        Vector3 offset = player.position - transform.position;
        offset.y *= 0.5f;
        if (offset.sqrMagnitude > pickupRadius * pickupRadius)
        {
            return;
        }

        ShootingController weapon = ShootingController.Active;
        if (weapon == null)
        {
            return;
        }

        int added = weapon.AddReserveMagazines(magazines);
        if (added <= 0)
        {
            if (Time.time >= nextFullNotice)
            {
                nextFullNotice = Time.time + 2.5f;
                Collected?.Invoke(0);
            }

            return;
        }

        AudioSource.PlayClipAtPoint(ProceduralSfx.Pickup, transform.position, 1f);
        Collected?.Invoke(added);
        Destroy(gameObject);
    }
}
