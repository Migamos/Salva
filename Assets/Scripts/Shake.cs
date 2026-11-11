
using UnityEngine;
using System.Collections;

public class Shake : MonoBehaviour
{
    public AnimationCurve curve;
    public float duration;
    public float strength;
    public float shakeSpeed;

    [Header("Drop")]
    [SerializeField] private GameObject itemToDrop;
    [SerializeField] private Transform dropPoint;
    [SerializeField] private bool dropOnlyOnce = true;
    [SerializeField] private GameObject replacementObject;

    private bool isShaking = false;
    private bool itemDropped = false;

    private void Start()
    {
        if (itemToDrop != null && itemToDrop != gameObject && itemToDrop.scene.IsValid())
            itemToDrop.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        StartWhenPlayerTouches(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        StartWhenPlayerTouches(collision.collider);
    }

    private void StartWhenPlayerTouches(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerMovement>() != null)
            StartShake();
    }

    public void StartShake()
    {
        if (!isShaking)
        {
            StartCoroutine(Shaking());
        }
    }

    IEnumerator Shaking()
    {
        isShaking = true;

        Vector3 startPosition = transform.position;
        float elapsedTime = 0f;
        float shakeDuration = Mathf.Max(duration, 0.01f);
        AnimationCurve shakeCurve = curve != null && curve.length > 0
            ? curve
            : AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

        while (elapsedTime < shakeDuration)
        {
            elapsedTime += Time.deltaTime;

            float progress = elapsedTime / shakeDuration;
            float shakeStrength = shakeCurve.Evaluate(progress);

            float x = Mathf.PerlinNoise(Time.time * shakeSpeed, 0f) - 0.5f;
            float y = Mathf.PerlinNoise(0f, Time.time * shakeSpeed) - 0.5f;

            Vector3 offset = new Vector3(x, y, 0f) * 2f * strength * shakeStrength;

            transform.position = startPosition + offset;

            yield return null;
        }

        transform.position = startPosition;
        isShaking = false;

        if (itemToDrop != null && (!dropOnlyOnce || !itemDropped))
        {
            Transform spawnPoint = dropPoint != null ? dropPoint : transform;
            GameObject droppedItem = Instantiate(
                itemToDrop, spawnPoint.position, spawnPoint.rotation);
            droppedItem.SetActive(true);
            itemDropped = true;
        }

        if (replacementObject != null && replacementObject != gameObject)
        {
            replacementObject.SetActive(true);
            gameObject.SetActive(false);
        }
    }
}
