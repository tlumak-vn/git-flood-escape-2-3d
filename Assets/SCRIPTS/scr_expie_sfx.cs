using UnityEngine;
using UnityEngine.InputSystem;

public class scr_expie_sfx : MonoBehaviour
{
    public AudioSource sfx_bark;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.xKey.wasPressedThisFrame) 
            {
                // clip — это встроенная ссылка на аудиофайл, который вы перетащили в AudioSource
                sfx_bark.PlayOneShot(sfx_bark.clip); 
            }
    }
}
