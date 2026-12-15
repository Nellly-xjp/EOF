using UnityEngine;

public class InfiniteBackground : MonoBehaviour
{
    [Range(0f, 1f)]
    public float parallaxEffect = 0.5f;

    private Transform cam;
    private float startPosX;
    private float spriteWidth;

    void Start()
    {
        cam = Camera.main.transform;
        startPosX = transform.position.x;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        spriteWidth = sr.bounds.size.x;

        CreateClone(-spriteWidth);
        CreateClone(spriteWidth);
    }

    void CreateClone(float offsetX)
    {
        GameObject clone = new GameObject(gameObject.name + "_Clone");
        clone.layer = gameObject.layer; // ѕереносимо шар Ground на коп≥њ
        clone.transform.SetParent(transform);
        clone.transform.localPosition = new Vector3(offsetX / transform.lossyScale.x, 0f, 0f);
        clone.transform.localScale = Vector3.one;

        SpriteRenderer originalSr = GetComponent<SpriteRenderer>();
        SpriteRenderer cloneSr = clone.AddComponent<SpriteRenderer>();
        cloneSr.sprite = originalSr.sprite;
        cloneSr.sortingLayerID = originalSr.sortingLayerID;
        cloneSr.sortingOrder = originalSr.sortingOrder;
        cloneSr.color = originalSr.color;

        // якщо на шар≥ Ї л≥н≥€ земл≥ (EdgeCollider2D) Ч коп≥юЇмо њњ теж
        EdgeCollider2D origEdge = GetComponent<EdgeCollider2D>();
        if (origEdge != null)
        {
            EdgeCollider2D cloneEdge = clone.AddComponent<EdgeCollider2D>();
            cloneEdge.points = origEdge.points;
            cloneEdge.edgeRadius = origEdge.edgeRadius;
        }
    }

    void LateUpdate()
    {
        float distance = cam.position.x * (1f - parallaxEffect);
        float movement = cam.position.x * parallaxEffect;

        transform.position = new Vector3(startPosX + distance, transform.position.y, transform.position.z);

        if (movement > startPosX + spriteWidth)
            startPosX += spriteWidth;
        else if (movement < startPosX - spriteWidth)
            startPosX -= spriteWidth;
    }
}