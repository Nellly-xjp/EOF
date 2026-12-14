using UnityEngine;

public class PlayerLook : MonoBehaviour
{
    public Sprite[] sprites; // 0: ¬гору, 1: ¬л≥во, 2: ¬низ, 3: ¬право
    private SpriteRenderer spriteRenderer;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 dir = mousePos - transform.position;

        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
        {
            spriteRenderer.sprite = dir.x > 0 ? sprites[3] : sprites[1];
        }
        else
        {
            spriteRenderer.sprite = dir.y > 0 ? sprites[0] : sprites[2];
        }
    }
}