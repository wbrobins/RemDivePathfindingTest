using System.Collections;
using UnityEngine;

public class Door : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private BoxCollider boxCollider;
    [SerializeField] private bool locked = false;
    [SerializeField] private Light onLight;

    private Coroutine routine;
    private bool playerInRange;
    
    void Start()
    {
        if (locked && onLight != null)
        {
            onLight.enabled = false;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = true;
        if (!locked) OpenDoor();
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = false;
        if (!locked) CloseDoor();
    }

    private void OpenDoor()
    {
        if (routine != null) StopCoroutine(routine);
        animator.ResetTrigger("Close");
        animator.SetTrigger("Open");
        audioSource.Play();
        routine = StartCoroutine(OpenRoutine());
    }

    private void CloseDoor()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        animator.ResetTrigger("Open");
        animator.SetTrigger("Close");
        audioSource.Play();
    }

    IEnumerator OpenRoutine()
    {
        yield return null;

        yield return new WaitUntil(() =>
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            return info.IsName("Open") && info.normalizedTime >= 1f;
        });

        routine = null;
    }

    public void Unlock()
    {
        locked = false;
        if (onLight != null)
        {
            onLight.enabled = true;
        }

        if (playerInRange) OpenDoor();
    }

    public void Lock()
    {
        locked = true;
        if (onLight != null)
        {
            onLight.enabled = false;
        }
        CloseDoor();
    }
}