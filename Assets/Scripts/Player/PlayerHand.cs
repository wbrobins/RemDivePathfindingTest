using System.Collections;
using UnityEngine;

public class PlayerHand : MonoBehaviour
{
    private bool carrying = false;
    [SerializeField] private float throwForce = 10f;
    [SerializeField] private new GameObject camera;
    [SerializeField] private GameObject playerWeaponObj;
    private PlayerWeapon playerWeapon;
    private GameObject weaponRenderer;

    [SerializeField] private CarryableBehavior currentCarryable;

    public bool Carrying => carrying;

    void Awake()
    {
        playerWeapon = playerWeaponObj.GetComponent<PlayerWeapon>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (!carrying)
            {
                Vector3 origin = camera.transform.position;
                Vector3 direction = camera.transform.forward;

                Debug.DrawRay(origin, direction * 10f, Color.yellow, 1f);

                if (Physics.Raycast(origin, direction, out RaycastHit hit, 10f))
                {
                    if (hit.collider.TryGetComponent(out CarryableBehavior carryable))
                    {
                        weaponRenderer = playerWeaponObj.transform.GetChild(0).gameObject;
                        weaponRenderer.SetActive(false);
                        currentCarryable = carryable;
                        currentCarryable.Pickup(transform);
                        carrying = true;
                    }
                    else
                    {
                        WorldButton button = hit.collider.GetComponentInParent<WorldButton>();
                        if (button != null) button.Press();
                    }
                }
            }
            else if (carrying && currentCarryable != null)
            {
                Vector3 direction = camera.transform.forward;
                currentCarryable.Drop(direction);
                currentCarryable = null;
                carrying = false;
                weaponRenderer = playerWeaponObj.transform.GetChild(0).gameObject;
                weaponRenderer.SetActive(true);
            }
        }

        if (Input.GetMouseButtonDown(0) && carrying && !playerWeapon.Shooting && currentCarryable != null)
        {
            currentCarryable.Throw(camera.transform.forward, throwForce);
            currentCarryable = null;
            weaponRenderer = playerWeaponObj.transform.GetChild(0).gameObject;
            weaponRenderer.SetActive(true);
            StartCoroutine(ThrowRoutine());
        }
    }

    IEnumerator ThrowRoutine()
    {
        yield return new WaitForSeconds(.5f);
        carrying = false;
    }
}
