using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Put on the top object of the player and of the enemy
[DefaultExecutionOrder(85)]
public class IdleFacing : MonoBehaviour
{
    [SerializeField] private string opponentTag = "Enemy";   // "Player" on the enemy
    [SerializeField] private float facingOffset = 0f;        // 90, -90 or 180 if wrong
    [SerializeField] private float turnSpeed = 540f;

    [SerializeField] private AnimationClip idleAnimation;    // tick Loop Time
    [SerializeField, Range(0.1f, 3f)] private float idleSpeed = 1f;
    [SerializeField] private float blendSpeed = 6f;

    private Transform opponent;
    private Animator animator;
    private Health health;
    private SkinnedMeshRenderer body;
    private PlayableGraph graph;
    private AnimationPlayableOutput output;
    private AnimationClipPlayable idle;
    private float yaw, weight;
    private bool hasAim;

    private void Start()
    {
        animator = GetComponentInChildren<Animator>();
        health = GetComponentInChildren<Health>();
        body = GetComponentInChildren<SkinnedMeshRenderer>();
        yaw = transform.eulerAngles.y;

        GameObject other = GameObject.FindWithTag(opponentTag);
        if (other != null && other != gameObject) opponent = other.transform;
        else Debug.LogWarning($"{name}: set Opponent Tag to the other character's tag", this);

        if (animator == null || idleAnimation == null) return;

        foreach (AnimatorControllerParameter p in animator.parameters)
            if (p.name == "aim") hasAim = true;

        graph = PlayableGraph.Create("Idle");
        output = AnimationPlayableOutput.Create(graph, "Idle", animator);
        idle = AnimationClipPlayable.Create(graph, idleAnimation);
        output.SetSourcePlayable(idle);
        output.SetWeight(0f);
        graph.Play();
    }

    private void Update()
    {
        if (!graph.IsValid()) return;

        if (health != null && health.IsDead)
        {
            graph.Destroy();      // let the death animation play
            return;
        }

        bool busy = (hasAim && animator.GetBool("aim")) ||
                    (health != null && health.IsPlayingClip);

        weight = Mathf.MoveTowards(weight, busy ? 0f : 1f, blendSpeed * Time.deltaTime);
        output.SetWeight(weight);
        idle.SetSpeed(idleSpeed);
    }

    private void LateUpdate()
    {
        if (opponent == null || (health != null && health.IsDead)) return;

        Vector3 direction = Vector3.ProjectOnPlane(
            opponent.position - transform.position, Vector3.up);
        if (direction.sqrMagnitude < 0.01f) return;

        float goal = Quaternion.LookRotation(direction).eulerAngles.y + facingOffset;
        yaw = Mathf.MoveTowardsAngle(yaw, goal, turnSpeed * Time.deltaTime);

        // Turn around the visible body, so it stays in place
        Vector3 centre = body != null ? body.bounds.center : transform.position;
        transform.RotateAround(centre, Vector3.up,
                               Mathf.DeltaAngle(transform.eulerAngles.y, yaw));
    }

    private void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }
}
