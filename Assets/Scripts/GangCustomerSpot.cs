using UnityEngine;

public class GangCustomerSpot : MonoBehaviour
{
    public GangDealMinigame minigame;

    private void Awake()
    {
        if (minigame == null)
        {
            minigame = FindFirstObjectByType<GangDealMinigame>();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (minigame != null)
        {
            minigame.SetPlayerAtCustomer(this, true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (minigame != null)
        {
            minigame.SetPlayerAtCustomer(this, false);
        }
    }
}