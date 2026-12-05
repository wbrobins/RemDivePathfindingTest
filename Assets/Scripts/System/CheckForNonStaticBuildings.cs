using UnityEngine;

public class CheckForNonStaticBuildings : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if(other.tag == "Building" && !other.gameObject.isStatic)
        {
            other.gameObject.SetActive(false);
        }
    }
}
