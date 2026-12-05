using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class EscapeDoor : MonoBehaviour
{
    [Header("Cíl teleportace")]
    public Transform teleportDestination;
    public string targetSceneName = "";

    [Header("Klíč a UI")]
    [Tooltip("Přetáhni sem přímo ItemData asset klíče KeyDoorsStart z okna Project")]
    public ItemData requiredKeyItem;
    public Inventory playerInventory;
    public GameObject interactPromptUI;

    private bool playerInRange;
    private Transform playerTransform;

    private void Awake()
    {
        if (teleportDestination == null)
        {
            GameObject targetObj = GameObject.Find("TeleportTargetEscape");
            if (targetObj != null)
                teleportDestination = targetObj.transform;
        }

        if (playerInventory == null)
            playerInventory = FindFirstObjectByType<Inventory>();
    }

    private void Start()
    {
        if (interactPromptUI != null)
            interactPromptUI.SetActive(false);
    }

    private void Update()
    {
        bool hasKey = HasRequiredKey();

        if (playerInRange && interactPromptUI != null)
            interactPromptUI.SetActive(hasKey);

        if (playerInRange && hasKey && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            Teleport();
    }

    private bool HasRequiredKey()
    {
        if (playerInventory == null || requiredKeyItem == null)
            return false;

        foreach (var s in playerInventory.slots)
        {
            if (s == null || s.IsEmpty || s.item == null)
                continue;

            if (s.item == requiredKeyItem)
                return true;
        }

        return false;
    }

    private void Teleport()
    {
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        playerInRange = false;
        if (interactPromptUI != null)
            interactPromptUI.SetActive(false);

        if (!string.IsNullOrEmpty(targetSceneName))
        {
            SceneManager.LoadScene(targetSceneName);
            playerTransform = null;
            return;
        }

        if (playerTransform == null || teleportDestination == null) return;

        CharacterController cc = playerTransform.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        playerTransform.position = teleportDestination.position;
        playerTransform.rotation = teleportDestination.rotation;

        if (cc != null) cc.enabled = true;
        playerTransform = null;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = true;
        playerTransform = other.transform;

        if (playerInventory == null)
            playerInventory = other.GetComponentInParent<Inventory>();

        if (interactPromptUI != null)
            interactPromptUI.SetActive(HasRequiredKey());
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playerInRange = false;
        playerTransform = null;

        if (interactPromptUI != null)
            interactPromptUI.SetActive(false);
    }
}