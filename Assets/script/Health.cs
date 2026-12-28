using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class Health : MonoBehaviour
{
    [System.Serializable]
    public class HitZone
    {
        public string displayName;
        public Collider collider;
        public float damage;
        public bool instantKill;
        public Color textColor;
        public UnityEvent onHit;             // sound, particles, etc.
        [HideInInspector] public bool initialized;
    }

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Hit Boxes (set the size of this list)")]
    [SerializeField] private List<HitZone> hitZones = new List<HitZone>();

    [Header("Damage Rules")]
    [SerializeField] private bool scaleWithArrowSpeed = false;
    [SerializeField] private float referenceSpeed = 20f;

    [Header("Hit Text")]
    [SerializeField] private string hitMessage = "{part} HIT!  -{damage}";
    [SerializeField] private float textDuration = 1.5f;
    [SerializeField, Range(0.02f, 0.2f)] private float textSize = 0.06f;
    [SerializeField, Range(0f, 0.85f)] private float textHeight = 0.12f;   // 0 = top

    [Header("Canvas UI (place these anywhere)")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private TMP_Text healthText;                    // optional
    [SerializeField] private string healthFormat = "{current} / {max}";

    [Header("Death")]
    [SerializeField] private bool fallOnDeath = true;
    [SerializeField] private float fallTime = 0.6f;
    [SerializeField] private UnityEvent onDeath;

    private float currentHealth;
    private bool isDead;

    public bool IsDead => isDead;

    // Fills sensible defaults when you add a new hit box in the Inspector
    private void OnValidate()
    {
        foreach (HitZone zone in hitZones)
        {
            if (zone.initialized) continue;
            zone.displayName = "Body";
            zone.damage = 25f;
            zone.textColor = Color.yellow;
            zone.initialized = true;
        }
    }

    private void Awake()
    {
        currentHealth = maxHealth;
        UpdateUI();

        // Connect every listed collider to this script
        foreach (HitZone zone in hitZones)
        {
            if (zone.collider == null) continue;

            Hitbox box = zone.collider.GetComponent<Hitbox>();
            if (box == null)
                box = zone.collider.gameObject.AddComponent<Hitbox>();

            box.Setup(this, zone.collider);
        }
    }

    public void HitZoneStruck(Collider struck, float impactSpeed)
    {
        if (isDead) return;

        HitZone zone = hitZones.Find(z => z.collider == struck);
        if (zone == null) return;

        float damage = zone.damage;
        if (scaleWithArrowSpeed)
            damage *= impactSpeed / Mathf.Max(referenceSpeed, 0.01f);
        if (zone.instantKill)
            damage = currentHealth;

        HitDisplay.Show(
            hitMessage.Replace("{part}", zone.displayName)
                      .Replace("{damage}", damage.ToString("0")),
            zone.textColor, textDuration, textSize, textHeight);

        zone.onHit?.Invoke();
        TakeDamage(damage);
    }

    public void TakeDamage(float damage)
    {
        if (isDead) return;

        currentHealth = Mathf.Max(currentHealth - damage, 0f);
        UpdateUI();
        if (currentHealth <= 0f)
            Die();
    }

    private void Die()
    {
        isDead = true;

        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;

        if (TryGetComponent(out Animator animator))
            animator.enabled = false;

        onDeath?.Invoke();

        if (fallOnDeath)
            StartCoroutine(FallDown());
    }

    private IEnumerator FallDown()
    {
        Quaternion start = transform.rotation;
        Quaternion end = Quaternion.AngleAxis(-90f, transform.right) * start;

        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(fallTime, 0.01f))
        {
            transform.rotation = Quaternion.Slerp(start, end, t * t);
            yield return null;
        }
        transform.rotation = end;
    }

    private void UpdateUI()
    {
        if (healthSlider != null)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }

        if (healthText != null)
            healthText.text = healthFormat
                .Replace("{current}", currentHealth.ToString("0"))
                .Replace("{max}", maxHealth.ToString("0"));
    }
}