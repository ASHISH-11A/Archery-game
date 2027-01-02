using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Animations;
using UnityEngine.Playables;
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
        public GameObject hitEffect;         // your own effect; empty = blood
        public float effectSize;             // 0 = normal, 2 = double
        public AnimationClip hitAnimation;   // drag a clip: plays when hurt
        public AnimationClip deathAnimation; // drag a clip: plays when this hit kills
        [HideInInspector] public bool initialized;
    }

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Hit Boxes (set the size of this list)")]
    [SerializeField] private List<HitZone> hitZones = new List<HitZone>();

    [Header("Blood and Hit Effects")]
    [SerializeField] private bool showBlood = true;
    [SerializeField] private Color bloodColor = new Color(0.6f, 0f, 0f, 1f);
    [SerializeField] private float bloodSize = 0.08f;
    [SerializeField] private int bloodAmount = 40;
    [SerializeField] private float effectLifetime = 3f;   // for your own effects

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

    [Header("Animation")]
    [SerializeField] private Animator animator;          // empty = found automatically
    [SerializeField] private Behaviour[] disableOnDeath; // extra scripts to stop
    [SerializeField] private float blendTime = 0.15f;    // smooths the change

    [Header("Animation Speed (1 = normal)")]
    [SerializeField, Range(0.1f, 3f)] private float normalSpeed = 1f;  // idle, aim, fire
    [SerializeField, Range(0.1f, 3f)] private float hitSpeed = 1f;
    [SerializeField, Range(0.1f, 3f)] private float deathSpeed = 1f;

    private PlayableGraph graph;
    private Coroutine clipRoutine;
    private bool rootMotion;

    private HitZone lastZone;

    [Header("Death")]
    [SerializeField] private bool fallOnDeath = true;
    [SerializeField] private float fallTime = 0.6f;
    [SerializeField] private UnityEvent onDeath;

    private float currentHealth;
    private bool isDead;

    public bool IsDead => isDead;
    public bool IsPlayingClip => graph.IsValid();
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;

    // Used by RandomWalk: plays a looping clip until StopAnimation
    public void PlayLoop(AnimationClip clip, float speed = 1f)
    {
        StopClip();
        if (clip == null || animator == null) return;

        rootMotion = animator.applyRootMotion;
        animator.applyRootMotion = false;

        graph = PlayableGraph.Create("WalkAnimation");
        var output = AnimationPlayableOutput.Create(graph, "Walk", animator);
        var loop = AnimationClipPlayable.Create(graph, clip);
        loop.SetSpeed(speed);
        output.SetSourcePlayable(loop);
        graph.Play();
    }

    public void StopAnimation()
    {
        if (!isDead) StopClip();
    }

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
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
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

        SpawnHitEffect(zone);
        zone.onHit?.Invoke();
        lastZone = zone;                     // decides which animation plays
        TakeDamage(damage);

        if (!isDead)
            PlayClip(zone.hitAnimation, false);
    }

    private void SpawnHitEffect(HitZone zone)
    {
        Vector3 point = ArrowPhysics.LastHitPoint;
        Vector3 normal = ArrowPhysics.LastHitNormal;
        float size = zone.effectSize > 0f ? zone.effectSize : 1f;

        if (zone.hitEffect != null)
        {
            GameObject effect = Instantiate(zone.hitEffect, point,
                                            Quaternion.LookRotation(normal));
            effect.transform.localScale *= size;
            Destroy(effect, effectLifetime);
        }
        else if (showBlood)
        {
            HitEffects.Blood(point, normal, bloodColor,
                             bloodSize * size, Mathf.RoundToInt(bloodAmount * size));
        }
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

        // Stop the bow scripts so they don't fight the death animation
        foreach (MonoBehaviour script in GetComponentsInChildren<MonoBehaviour>())
        {
            if (script is BowmasterAnimationController || script is BowMovement ||
                script is BowmasterArrowSpawner)
                script.enabled = false;
        }
        foreach (Behaviour script in disableOnDeath)
            if (script != null) script.enabled = false;

        onDeath?.Invoke();

        if (lastZone != null && lastZone.deathAnimation != null && animator != null)
        {
            PlayClip(lastZone.deathAnimation, true);
        }
        else
        {
            StopClip();
            if (animator != null) animator.enabled = false;
            if (fallOnDeath) StartCoroutine(FallDown());
        }
    }

    // Plays a clip over the Animator, without any Animator setup
    private void Update()
    {
        if (animator != null) animator.speed = normalSpeed;
    }

    private void PlayClip(AnimationClip clip, bool holdLastFrame)
    {
        if (clip == null || animator == null) return;

        StopClip();
        rootMotion = animator.applyRootMotion;
        animator.applyRootMotion = false;    // stops the character sliding

        graph = PlayableGraph.Create("HitAnimation");
        var output = AnimationPlayableOutput.Create(graph, "Hit", animator);
        var playable = AnimationClipPlayable.Create(graph, clip);
        float speed = holdLastFrame ? deathSpeed : hitSpeed;
        playable.SetSpeed(speed);
        output.SetSourcePlayable(playable);
        output.SetWeight(0f);
        graph.Play();

        clipRoutine = StartCoroutine(RunClip(output, playable, clip.length, speed, holdLastFrame));
    }

    private IEnumerator RunClip(AnimationPlayableOutput output, AnimationClipPlayable playable,
                                float length, float speed, bool holdLastFrame)
    {
        float blend = Mathf.Max(blendTime, 0.01f);

        for (float t = 0f; t < length; t += Time.deltaTime * speed)
        {
            float weight = Mathf.Clamp01(t / blend);
            if (!holdLastFrame)
                weight = Mathf.Min(weight, Mathf.Clamp01((length - t) / blend));
            output.SetWeight(weight);
            yield return null;
        }

        if (holdLastFrame)
        {
            output.SetWeight(1f);
            playable.SetTime(length - 0.001f);
            playable.SetSpeed(0);           // stay lying down
        }
        else
        {
            clipRoutine = null;
            StopClip();                     // back to the normal Animator
        }
    }

    private void StopClip()
    {
        if (clipRoutine != null) StopCoroutine(clipRoutine);
        clipRoutine = null;

        if (graph.IsValid())
        {
            graph.Destroy();
            if (animator != null) animator.applyRootMotion = rootMotion;
        }
    }

    private void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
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