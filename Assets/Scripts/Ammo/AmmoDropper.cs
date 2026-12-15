using UnityEngine;

/// <summary>
/// Lets dead zombies drop ammo boxes. The chance goes up when the player is
/// running low, so a fight never ends with no way to reload.
/// </summary>
public class AmmoDropper : MonoBehaviour
{
    public static AmmoDropper Instance { get; private set; }

    [SerializeField] private AmmoPickup ammoBoxPrefab;
    [SerializeField, Range(0f, 1f)] private float dropChance = 0.35f;
    [SerializeField, Range(0f, 1f)] private float lowAmmoDropChance = 0.75f;
    [SerializeField, Min(1)] private int maxDroppedBoxes = 6;
    [SerializeField, Min(1f)] private float droppedBoxLifetime = 35f;

    private readonly System.Collections.Generic.List<AmmoPickup> dropped = new System.Collections.Generic.List<AmmoPickup>();

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>Called by a zombie when it dies.</summary>
    public static void OnZombieDied(Vector3 position)
    {
        if (Instance != null)
        {
            Instance.TryDrop(position);
        }
    }

    private void TryDrop(Vector3 position)
    {
        if (ammoBoxPrefab == null)
        {
            return;
        }

        dropped.RemoveAll(box => box == null);
        if (dropped.Count >= maxDroppedBoxes)
        {
            return;
        }

        float chance = dropChance;
        ShootingController weapon = ShootingController.Active;
        if (weapon != null)
        {
            if (weapon.IsReserveFull)
            {
                return;
            }

            if (weapon.CurrentAmmo + weapon.ReserveAmmo <= weapon.MagazineSize)
            {
                chance = lowAmmoDropChance;
            }
        }

        if (Random.value > chance)
        {
            return;
        }

        Vector3 spot = position;
        RaycastHit[] hits = Physics.RaycastAll(position + Vector3.up * 1.5f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
        float nearest = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            // Land on the ground, not on the zombie's own body.
            if (hit.collider.GetComponentInParent<ZombieAI>() != null
                || hit.collider.GetComponentInParent<WaypointZombieAI>() != null
                || hit.collider.CompareTag("Player"))
            {
                continue;
            }

            if (hit.distance < nearest)
            {
                nearest = hit.distance;
                spot = hit.point;
            }
        }

        AmmoPickup box = Instantiate(ammoBoxPrefab, spot, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        box.Lifetime = droppedBoxLifetime;
        dropped.Add(box);
    }
}
