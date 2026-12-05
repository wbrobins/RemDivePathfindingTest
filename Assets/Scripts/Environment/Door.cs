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

    void Start()
    {
        if (locked && onLight != null)
        {
            onLight.enabled = false;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || locked) return;

        if (routine != null) StopCoroutine(routine);
        animator.ResetTrigger("Close");
        animator.SetTrigger("Open");
        audioSource.Play();
        routine = StartCoroutine(OpenRoutine());
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player") || locked) return;

        if (routine != null) StopCoroutine(routine);
        routine = null;
        animator.ResetTrigger("Open");
        animator.SetTrigger("Close");
        audioSource.Play();
        //boxCollider.enabled = true;
    }

    IEnumerator OpenRoutine()
    {
        yield return null;

        yield return new WaitUntil(() =>
        {
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            return info.IsName("Open") && info.normalizedTime >= 1f;
        });

        //boxCollider.enabled = false;
        routine = null;
    }

    public void Unlock()
    {
        locked = false;
        if (onLight != null)
        {
            onLight.enabled = true;
        }
    }

    public void Lock()
    {
        locked = true;
        if (onLight != null)
        {
            onLight.enabled = false;
        }
        animator.ResetTrigger("Open");
        animator.SetTrigger("Close");
    }
}