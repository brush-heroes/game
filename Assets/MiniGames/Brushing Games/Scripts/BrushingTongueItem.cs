using System.Collections;
using UnityEngine;

public class BrushingTongueItem : MonoBehaviour
{
    [Header("Tipo de item")]
    public bool isDirt = true;

    [Header("Movimiento")]
    public float speed = 2f;

    private Vector2 direction;
    private Collider2D tongueBounds;
    private TongueGameManager manager;
    private SpriteRenderer spriteRenderer;
    private bool isBusy;
    private Coroutine warningBlinkRoutine;

    public bool CanInteract => !isBusy && gameObject.activeInHierarchy;

    public void Init(Collider2D bounds, TongueGameManager gameManager)
    {
        tongueBounds = bounds;
        manager = gameManager;
        spriteRenderer = GetComponent<SpriteRenderer>();

        direction = Random.insideUnitCircle.normalized;

        if (direction == Vector2.zero)
            direction = Vector2.right;
    }

    private void Update()
    {
        if (isBusy || tongueBounds == null)
            return;

        transform.Translate(direction * speed * Time.deltaTime);
        CheckBounds();
    }

    private void CheckBounds()
    {
        if (!tongueBounds.OverlapPoint(transform.position))
        {
            direction *= -1;
            transform.Translate(direction * speed * Time.deltaTime * 2f);
        }
    }

    public void Select()
    {
        if (!CanInteract || manager == null)
            return;

        if (isDirt)
            manager.RemoveDirt(this);
        else
            manager.ClickedHygieneItem(this);
    }

    public void SetBusy(bool busy)
    {
        isBusy = busy;
    }

    public void StartIdleWarningBlink(float interval)
    {
        StopIdleWarningBlink();
        warningBlinkRoutine = StartCoroutine(CoIdleWarningBlink(interval));
    }

    public void StopIdleWarningBlink()
    {
        if (warningBlinkRoutine != null)
        {
            StopCoroutine(warningBlinkRoutine);
            warningBlinkRoutine = null;
        }

        if (spriteRenderer != null)
            spriteRenderer.enabled = true;
    }

    private IEnumerator CoIdleWarningBlink(float interval)
    {
        while (true)
        {
            if (spriteRenderer != null)
                spriteRenderer.enabled = !spriteRenderer.enabled;

            yield return new WaitForSeconds(interval);
        }
    }
}
