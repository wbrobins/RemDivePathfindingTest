using UnityEngine;
using UnityEngine.Events;
using System.Collections;
using UnityEngine.UI;

public class WorldButton : MonoBehaviour
{
    [SerializeField] private UnityEvent onPressed;
    [SerializeField] private float cooldown = 1f;
    [SerializeField] private bool oneShot = false;
    [SerializeField] private Color buttonColor = Color.red;

    [Header("Optional press feedback")]
    [SerializeField] private Transform buttonVisual;
    [SerializeField] private Vector3 pressedOffset = new Vector3(0,-.05f, 0);
    [SerializeField] private AudioSource clickSound;
    [SerializeField] private Light buttonLight;

    private float nextPressTime;
    private bool used;
    private Vector3 startLocalPos;

    void Awake()
    {
        if(buttonVisual != null)
        {
            startLocalPos = buttonVisual.localPosition; 
            MeshRenderer meshRenderer = buttonVisual.GetComponent<MeshRenderer>();
            Material mat = meshRenderer.material;
            mat.color = buttonColor;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", buttonColor);
        } 

        if(buttonLight != null)
        {
            buttonLight.color = buttonColor;
        }
    }

    public void Press()
    {
        if (Time.time < nextPressTime || (oneShot && used)) return;

        nextPressTime = Time.time + cooldown;
        used = true;

        if (clickSound != null) clickSound.Play();
        onPressed.Invoke();

        if (buttonVisual != null)
        {
            StopAllCoroutines();
            StartCoroutine(PressAnim());
        }
    }

    private IEnumerator PressAnim()
    {
        buttonVisual.localPosition = startLocalPos + pressedOffset;
        yield return new WaitForSeconds(.15f);
        buttonVisual.localPosition = startLocalPos;
    }
}
