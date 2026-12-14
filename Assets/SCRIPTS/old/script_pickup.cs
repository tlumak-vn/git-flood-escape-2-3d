using System;
using UnityEngine;

public class script_pickup : MonoBehaviour
{
    [Header("Анімація")]
    public float float_height = 0.05f;
    public float float_speed = 2;
    public float rotation_speed = 80f;

    [Header("Звук")]
    public AudioClip sfx_coin;
    public float volume_coin = 1f;

    private Vector3 start_position;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        start_position = transform.position;
        //print(start_position);
    }

    // Update is called once per frame
    void Update()
    {
        //Rotate
        transform.Rotate(0f, rotation_speed * Time.deltaTime, 0f, Space.World);
        //Levitation
        float newY = start_position.y + Mathf.Sin(Time.time * float_speed) * float_height;
        transform.position = new Vector3(start_position.x, newY ,start_position.z);
    }

    public void fn_pickup_sound()
    {
        if (sfx_coin != null)
        {
           AudioSource.PlayClipAtPoint(sfx_coin, transform.position, volume_coin);
        }
    }
}
