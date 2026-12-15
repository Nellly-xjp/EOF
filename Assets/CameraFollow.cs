using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform player;       // Сюди перетягнемо об'єкт Player
    public float smoothSpeed = 8f; // Плавність руху камери
    public float offsetX = 2f;     // Зміщення вперед, щоб гравець бачив більше дороги попереду

    private float fixedY;
    private float fixedZ;

    void Start()
    {
        // Запам'ятовуємо висоту камери, щоб вона не дьоргалась при стрибках
        fixedY = transform.position.y;
        fixedZ = transform.position.z;
    }

    void LateUpdate()
    {
        if (player == null) return;

        float targetX = player.position.x + offsetX;
        float smoothedX = Mathf.Lerp(transform.position.x, targetX, smoothSpeed * Time.deltaTime);

        transform.position = new Vector3(smoothedX, fixedY, fixedZ);
    }
}