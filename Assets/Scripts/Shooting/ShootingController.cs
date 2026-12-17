using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class ShootingController : MonoBehaviour
{
    [SerializeField] private Transform firePoint;
    [SerializeField, Min(0.01f)] private float fireRate = 0.1f;
    [SerializeField] private bool automaticFire = true;

    [SerializeField, Min(0f)] private float fireRange = 10f;
    [SerializeField] private LayerMask targetLayer;
    [SerializeField, Min(1)] private int magazineSize = 30;
    [SerializeField, Min(0)] private int reserveAmmo = 90;
    [SerializeField, Min(0f)] private float reloadTime = 1.5f;
    [SerializeField] private bool automaticReload = true;
    [Tooltip("Most reserve ammo this weapon can carry. 0 = twice the starting reserve.")]
    [SerializeField, Min(0)] private int maxReserveAmmo = 0;
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private GameObject hitIndicator;
    [SerializeField, Min(0f)] private float hitIndicatorDuration = 0.4f;

    [Header("Scope (M82 only)")]
    [SerializeField] private bool scopeEnabledForThisWeapon;
    [SerializeField] private GameObject scopeOverlay;
    [SerializeField] private CameraController cameraController;
    [SerializeField] private Transform viewModelRoot;
    [SerializeField, Min(1f)] private float scopeZoomMultiplier = 3f;
    [SerializeField, Range(0.01f, 1f)] private float scopeSensitivityMultiplier = 0.3f;

    public Animator animator;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip shootSound;
    [SerializeField] private AudioClip reloadSound;

    private float nextFireTime = 0f;
    private float reloadFinishTime = 0f;
    private int currentAmmo;
    private bool isReloading;
    private InputAction attackAction;
    private InputAction reloadAction;
    private Renderer[] viewModelRenderers;
    private bool[] originalRendererStates;
    private bool isScoped;
    private Coroutine hitIndicatorCoroutine;
    private float nextDryClickTime;

    /// <summary>The weapon the player is holding right now.</summary>
    public static ShootingController Active { get; private set; }

    /// <summary>Raised when the trigger is pulled on an empty magazine.</summary>
    public static event System.Action<ShootingController> DryFired;

    public int CurrentAmmo => currentAmmo;
    public int ReserveAmmo => reserveAmmo;
    public int MagazineSize => magazineSize;
    public int MaxReserveAmmo => maxReserveAmmo;
    public bool IsReserveFull => reserveAmmo >= maxReserveAmmo;
    public bool IsOutOfAmmo => currentAmmo <= 0 && reserveAmmo <= 0 && !isReloading;
    public bool IsReloading => isReloading;
    /// <summary>0 at the start of a reload, 1 when it is done.</summary>
    public float ReloadProgress => isReloading && reloadTime > 0f
        ? Mathf.Clamp01(1f - (reloadFinishTime - Time.time) / reloadTime)
        : 0f;
    public ParticleSystem muzzleFlash;
    public ParticleSystem bloodEffect;
    public int damagePerShot = 10;

    private void Awake()
    {
        currentAmmo = magazineSize;
        if (maxReserveAmmo <= 0)
        {
            maxReserveAmmo = Mathf.Max(magazineSize, reserveAmmo * 2);
        }

        UpdateAmmoUI();
        CacheViewModelRenderers();

        if (scopeOverlay != null)
        {
            scopeOverlay.SetActive(false);
        }

        if (hitIndicator != null)
        {
            hitIndicator.SetActive(false);
        }

        if (cameraController == null)
        {
            cameraController = FindFirstObjectByType<CameraController>();
        }

        if (scopeEnabledForThisWeapon && viewModelRoot == null)
        {
            Debug.LogError("Assign the M82 gun-and-hands root to View Model Root.", this);
        }

        if (scopeEnabledForThisWeapon && scopeOverlay == null)
        {
            Debug.LogError("Assign the Scope UI to Scope Overlay.", this);
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource == null)
        {
            audioSource = GetComponentInChildren<AudioSource>();
        }
    }

    private void OnEnable()
    {
        Active = this;
        UpdateAmmoUI();
        SetScoped(false);
        attackAction = InputSystem.actions.FindAction("Player/Attack");
        reloadAction = InputSystem.actions.FindAction("Player/Reload");
        attackAction?.Enable();
        reloadAction?.Enable();
    }

    private void OnDisable()
    {
        if (Active == this)
        {
            Active = null;
        }

        SetScoped(false);
        if (hitIndicatorCoroutine != null)
        {
            StopCoroutine(hitIndicatorCoroutine);
            hitIndicatorCoroutine = null;
        }

        if (hitIndicator != null)
        {
            hitIndicator.SetActive(false);
        }

        attackAction?.Disable();
        reloadAction?.Disable();
        animator?.SetBool("Shoot", false);
        animator?.ResetTrigger("Reload");
    }

    private void Update()
    {
        if (PauseMenu.IsPaused)
        {
            return;
        }

        bool shouldScope = scopeEnabledForThisWeapon
            && (GameManager.instance == null || !GameManager.instance.IsGameOver)
            && IsScopePressed();
        SetScoped(shouldScope);

        bool isAttackPressed = attackAction != null && attackAction.IsPressed();
        animator?.SetBool("Shoot", isAttackPressed && !isReloading && currentAmmo > 0);

        bool attackPressedThisFrame = attackAction != null && attackAction.WasPressedThisFrame();
        bool gameRunning = GameManager.instance == null || !GameManager.instance.IsGameOver;
        if (gameRunning && isAttackPressed && (currentAmmo <= 0 || isReloading))
        {
            // Holding the trigger on an empty gun keeps clicking, slowly.
            if (attackPressedThisFrame || Time.time >= nextDryClickTime)
            {
                DryFire();
            }

            // Nothing left at all: fall back to the melee bash.
            if (attackPressedThisFrame && currentAmmo <= 0 && reserveAmmo <= 0 && !isReloading)
            {
                MeleeAttack.Instance?.TryAttack();
            }
        }

        if (isReloading)
        {
            if (Time.time >= reloadFinishTime)
            {
                FinishReload();
            }

            return;
        }

        if (reloadAction != null && reloadAction.WasPressedThisFrame())
        {
            StartReload();
            return;
        }

        if (automaticReload && currentAmmo == 0)
        {
            StartReload();
            return;
        }

        if (attackAction == null)
        {
            return;
        }

        bool shouldShoot = automaticFire
            ? attackAction.IsPressed()
            : attackAction.WasPressedThisFrame();

        if (shouldShoot)
        {
            Shoot();
        }
    }

    private static bool IsScopePressed()
    {
        InputAction scopeAction = GameInput.Enabled("Scope");
        if (scopeAction != null)
        {
            return scopeAction.IsPressed();
        }

        return Mouse.current != null && Mouse.current.rightButton.isPressed;
    }

    private void DryFire()
    {
        nextDryClickTime = Time.time + 0.45f;
        if (audioSource != null)
        {
            audioSource.PlayOneShot(ProceduralSfx.DryClick, 0.9f);
        }

        DryFired?.Invoke(this);
    }

    /// <summary>
    /// Adds whole magazines to the reserve, up to the carry limit.
    /// Returns the rounds actually added (0 when the reserve is already full).
    /// </summary>
    public int AddReserveMagazines(int magazines)
    {
        int room = maxReserveAmmo - reserveAmmo;
        if (room <= 0 || magazines <= 0)
        {
            return 0;
        }

        int added = Mathf.Min(room, magazines * magazineSize);
        reserveAmmo += added;
        UpdateAmmoUI();
        return added;
    }

    private void Shoot()
    {
        if (firePoint == null || currentAmmo <= 0 || Time.time < nextFireTime)
        {
            return;
        }

        nextFireTime = Time.time + fireRate;
        currentAmmo--;
        UpdateAmmoUI();
        muzzleFlash.Play();

        if (audioSource != null && shootSound != null)
        {
            audioSource.PlayOneShot(shootSound);
        }

        if (Physics.Raycast(firePoint.position, firePoint.forward, out RaycastHit hit, fireRange,targetLayer))
        {
            ZombieAI zombieAI = hit.collider.GetComponentInParent<ZombieAI>();
            if (zombieAI != null)
            {
                ShowHitIndicator();
                zombieAI.TakeDamage(damagePerShot);
                SpawnBloodEffect(hit);
            }

            WaypointZombieAI waypointzombieAI = hit.collider.GetComponentInParent<WaypointZombieAI>();
            if (waypointzombieAI != null)
            {
                ShowHitIndicator();
                waypointzombieAI.TakeDamage(damagePerShot);
                SpawnBloodEffect(hit);
            }
        }
            
    }

    private void SpawnBloodEffect(RaycastHit hit)
    {
        if (bloodEffect == null)
        {
            return;
        }

        ParticleSystem blood = Instantiate(bloodEffect, hit.point, Quaternion.LookRotation(hit.normal));
        Destroy(blood.gameObject, blood.main.duration);
    }

    private void ShowHitIndicator()
    {
        if (hitIndicator == null)
        {
            return;
        }

        hitIndicator.SetActive(true);
        if (hitIndicatorCoroutine != null)
        {
            StopCoroutine(hitIndicatorCoroutine);
        }

        hitIndicatorCoroutine = StartCoroutine(HideHitIndicatorAfterDelay());
    }

    private IEnumerator HideHitIndicatorAfterDelay()
    {
        yield return new WaitForSecondsRealtime(hitIndicatorDuration);
        if (hitIndicator != null)
        {
            hitIndicator.SetActive(false);
        }

        hitIndicatorCoroutine = null;
    }

    private void StartReload()
    {
        if (isReloading || currentAmmo >= magazineSize || reserveAmmo <= 0)
        {
            return;
        }

        isReloading = true;
        reloadFinishTime = Time.time + reloadTime;

        if (audioSource != null && reloadSound != null)
        {
            audioSource.PlayOneShot(reloadSound);
        }

        animator?.SetBool("Shoot", false);
        animator?.SetTrigger("Reload");
    }

    private void FinishReload()
    {
        int ammoNeeded = magazineSize - currentAmmo;
        int ammoToLoad = Mathf.Min(ammoNeeded, reserveAmmo);

        currentAmmo += ammoToLoad;
        reserveAmmo -= ammoToLoad;
        isReloading = false;
        UpdateAmmoUI();
    }

    private void UpdateAmmoUI()
    {
        if (ammoText != null)
        {
            ammoText.text = $"{currentAmmo}/{reserveAmmo}";
        }
    }

    private void CacheViewModelRenderers()
    {
        if (viewModelRoot == null)
        {
            return;
        }

        viewModelRenderers = viewModelRoot.GetComponentsInChildren<Renderer>(true);
        originalRendererStates = new bool[viewModelRenderers.Length];
        for (int i = 0; i < viewModelRenderers.Length; i++)
        {
            originalRendererStates[i] = viewModelRenderers[i].enabled;
        }
    }

    private void SetScoped(bool aiming)
    {
        if (isScoped == aiming)
        {
            return;
        }

        isScoped = aiming;
        if (scopeOverlay != null)
        {
            scopeOverlay.SetActive(aiming);
        }

        if (cameraController != null)
        {
            cameraController.SetScopedAim(
                aiming,
                scopeZoomMultiplier,
                scopeSensitivityMultiplier);
        }

        if (viewModelRenderers == null)
        {
            return;
        }

        for (int i = 0; i < viewModelRenderers.Length; i++)
        {
            if (viewModelRenderers[i] != null)
            {
                viewModelRenderers[i].enabled = aiming ? false : originalRendererStates[i];
            }
        }
    }
}
