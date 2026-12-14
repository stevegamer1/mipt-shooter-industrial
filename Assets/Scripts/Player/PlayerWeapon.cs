
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerWeapon : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference fireAction;

    [Header("Weapon")]
    [SerializeField] private LayerMask targetsMask;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float damage = 25f;
    [SerializeField] private float range = 100f;

    [Header("Shot Visualization")]
    [SerializeField] private LineRenderer shotLine;
    [SerializeField] private float lineDuration = 0.05f;

    private Coroutine lineCoroutine;

    private void Awake()
    {
        shotLine.positionCount = 2;
        shotLine.useWorldSpace = true;
        shotLine.enabled = false;
    }

    private void OnEnable()
    {
        fireAction.action.Enable();
    }

    private void OnDisable()
    {
        fireAction.action.Disable();

        if (lineCoroutine != null)
        {
            StopCoroutine(lineCoroutine);
        }

        shotLine.enabled = false;
    }

    private void Update()
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState != GameManager.GameState.Playing)
        {
            return;
        }

        if (fireAction.action.WasPressedThisFrame())
        {
            Shoot();
        }
    }

    private void Shoot()
    {
        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        Vector3 endPoint = ray.origin + ray.direction * range;

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            range,
            targetsMask,
            QueryTriggerInteraction.Ignore))
        {
            endPoint = hit.point;

            Debug.Log("Hit: " + hit.collider.name);

            IDamageable damageable =
                hit.collider.GetComponentInParent<IDamageable>();

            if (damageable != null)
            {
                damageable.TakeDamage(damage);
            }
        }

        ShowShotLine(transform.position, endPoint);
    }

    private void ShowShotLine(Vector3 start, Vector3 end)
    {
        shotLine.SetPosition(0, start);
        shotLine.SetPosition(1, end);

        shotLine.enabled = true;

        if (lineCoroutine != null)
        {
            StopCoroutine(lineCoroutine);
        }

        lineCoroutine = StartCoroutine(HideShotLine());
    }

    private IEnumerator HideShotLine()
    {
        float timeLeft = lineDuration;
        while (timeLeft > 0.0f)
        {
            shotLine.SetPosition(0, transform.position);
            timeLeft -= Time.deltaTime;
            yield return null;
        }

        shotLine.enabled = false;
        lineCoroutine = null;
    }
}
