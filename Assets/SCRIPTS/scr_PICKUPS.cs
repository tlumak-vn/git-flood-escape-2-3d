using UnityEngine;

public class scr_PICKUPS : MonoBehaviour
{
    [Header("Анімація")]
    public float rotateSpeed = 90f;
    public float floatHeight = 0.05f;
    public float floatSpeed = 2f;

    [Header("Звук")]
    public AudioClip sfx_pickup;
    public float volume = 1f;

    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);

        float newY = startPosition.y + Mathf.Sin(Time.time * floatSpeed) * floatHeight;
        transform.position = new Vector3(startPosition.x, newY, startPosition.z);
    }

    public void PlayPickupSound()
    {
        if (sfx_pickup != null)
        {
            AudioSource.PlayClipAtPoint(sfx_pickup, transform.position, volume);
        }
    }
}