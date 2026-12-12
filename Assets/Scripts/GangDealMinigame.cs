using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using TMPro;

[Serializable]
public class GangCustomerEntry
{
    public string customerName = "Zákazník";
    public GangCustomerSpot customerSpot;
    [Tooltip("Volitelné: pokud necháš prázdné, použije se objekt z Customer Spot")]
    public GameObject customerObject;
    [Tooltip("Přetáhni sem ItemData asset pro Zbozi")]
    public ItemData requestedItem;
    public int sellAmountPerDeal = 1;
    public int yenRewardPerUnit = 100;
    [HideInInspector] public bool alreadyServed;

    public GameObject ResolveObject()
    {
        if (customerObject != null) return customerObject;
        return customerSpot != null ? customerSpot.gameObject : null;
    }
}

public class GangDealMinigame : MonoBehaviour
{
    [Header("Spuštění u startovního bodu")]
    [Tooltip("Objekt Minigame1Start s Collider (Is Trigger)")]
    public Collider startTriggerZone;
    public GameObject startPromptUI;

    [Header("Čas a cíl")]
    public float timeLimitSeconds = 120f;
    public int targetCustomersToServe = 10;
    [Tooltip("Kolik sekund zůstane viditelná závěrečná hláška před úplným vypnutím")]
    public float endMessageDuration = 3f;

    [Header("Zákazníci (10 postav ve scéně)")]
    public List<GangCustomerEntry> customers = new List<GangCustomerEntry>();

    [Header("Inventář a odměna")]
    public Inventory playerInventory;
    [Tooltip("Přetáhni sem ItemData asset pro Zbozi, které se přidá při startu minihry")]
    public ItemData startGoodsItem;
    public int startGoodsAmount = 10;
    [Tooltip("Přetáhni sem ItemData asset pro Yen")]
    public ItemData yenItem;

    [Header("UI")]
    [Tooltip("Rodičovský objekt (např. MinigameHUD) s texty časovače, postupu a stavu")]
    public GameObject minigameHUD;
    public GameObject interactPromptUI;
    public TMP_Text timerText;
    public TMP_Text progressText;
    public TMP_Text statusText;

    [Header("Konec minihry")]
    public UnityEvent onMinigameWon;
    public UnityEvent onMinigameLost;

    public bool IsRunning { get; private set; }

    private float remainingTime;
    private int servedCount;
    private bool playerInStartZone;
    private GangCustomerSpot activeCustomerSpot;
    private Coroutine endRoutine;

    private void Awake()
    {
        if (playerInventory == null)
        {
            playerInventory = FindFirstObjectByType<Inventory>();
        }

        if (startTriggerZone == null)
        {
            GameObject startObj = GameObject.Find("Minigame1Start");
            if (startObj != null)
            {
                startTriggerZone = startObj.GetComponent<Collider>();
            }
        }
    }

    private void Start()
    {
        if (minigameHUD != null) minigameHUD.SetActive(false);
        if (startPromptUI != null) startPromptUI.SetActive(false);
        if (interactPromptUI != null) interactPromptUI.SetActive(false);
        if (statusText != null) statusText.gameObject.SetActive(false);

        SetCustomersVisibility(false);
    }

    private void Update()
    {
        CheckStartZonePlayer();

        if (!IsRunning)
        {
            if (playerInStartZone && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                StartMinigame();
            }
            return;
        }

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            UpdateUI();
            EndMinigame(false);
            return;
        }

        UpdateUI();

        if (activeCustomerSpot != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            TrySellToActiveCustomer();
        }
    }

    private void CheckStartZonePlayer()
    {
        if (startTriggerZone == null || IsRunning)
        {
            playerInStartZone = false;
            if (startPromptUI != null) startPromptUI.SetActive(false);
            return;
        }

        bool inside = false;
        Bounds b = startTriggerZone.bounds;
        foreach (var col in Physics.OverlapBox(b.center, b.extents, startTriggerZone.transform.rotation))
        {
            if (col.CompareTag("Player"))
            {
                inside = true;
                break;
            }
        }

        playerInStartZone = inside;
        if (startPromptUI != null)
        {
            startPromptUI.SetActive(playerInStartZone);
        }
    }

    public void StartMinigame()
    {
        if (endRoutine != null)
        {
            StopCoroutine(endRoutine);
            endRoutine = null;
        }

        if (playerInventory == null)
        {
            playerInventory = FindFirstObjectByType<Inventory>();
        }

        if (playerInventory != null && startGoodsItem != null && startGoodsAmount > 0)
        {
            playerInventory.AddItem(startGoodsItem, startGoodsAmount);
        }

        servedCount = 0;
        remainingTime = timeLimitSeconds;
        activeCustomerSpot = null;
        IsRunning = true;

        foreach (var c in customers)
        {
            if (c != null)
            {
                c.alreadyServed = false;
            }
        }

        SetCustomersVisibility(true);

        if (startPromptUI != null) startPromptUI.SetActive(false);
        if (minigameHUD != null) minigameHUD.SetActive(true);
        if (timerText != null) timerText.gameObject.SetActive(true);
        if (progressText != null) progressText.gameObject.SetActive(true);
        if (statusText != null)
        {
            statusText.gameObject.SetActive(true);
            statusText.text = "Minihra spuštěna! Donášej Zbozi a mačkej [E].";
        }

        UpdateUI();
    }

    private void SetCustomersVisibility(bool visible)
    {
        foreach (var c in customers)
        {
            if (c == null) continue;
            GameObject obj = c.ResolveObject();
            if (obj != null)
            {
                obj.SetActive(visible);
            }
        }
    }

    public void SetPlayerAtCustomer(GangCustomerSpot spot, bool entered)
    {
        if (entered)
        {
            activeCustomerSpot = spot;
            if (IsRunning && interactPromptUI != null && CanCustomerBeServed(spot))
            {
                interactPromptUI.SetActive(true);
            }
        }
        else if (activeCustomerSpot == spot)
        {
            activeCustomerSpot = null;
            if (interactPromptUI != null)
            {
                interactPromptUI.SetActive(false);
            }
        }
    }

    private GangCustomerEntry FindEntryBySpot(GangCustomerSpot spot)
    {
        if (spot == null) return null;
        foreach (var c in customers)
        {
            if (c != null && c.customerSpot == spot)
                return c;
        }
        return null;
    }

    private bool CanCustomerBeServed(GangCustomerSpot spot)
    {
        var entry = FindEntryBySpot(spot);
        return entry != null && !entry.alreadyServed;
    }

    private void TrySellToActiveCustomer()
    {
        if (!IsRunning || activeCustomerSpot == null) return;

        var entry = FindEntryBySpot(activeCustomerSpot);
        if (entry == null || entry.alreadyServed) return;
        if (entry.requestedItem == null || playerInventory == null) return;

        int amountToSell = Mathf.Max(1, entry.sellAmountPerDeal);
        if (!HasEnoughInInventory(entry.requestedItem, amountToSell))
        {
            if (statusText != null)
            {
                statusText.gameObject.SetActive(true);
                statusText.text = $"Nemáš dost {entry.requestedItem.name} ({amountToSell}x).";
            }
            return;
        }

        RemoveItemFromInventory(entry.requestedItem, amountToSell);
        entry.alreadyServed = true;
        servedCount++;

        GameObject soldObj = entry.ResolveObject();
        if (soldObj != null)
        {
            soldObj.SetActive(false);
        }

        int totalYen = amountToSell * Mathf.Max(0, entry.yenRewardPerUnit);
        if (yenItem != null && totalYen > 0)
        {
            playerInventory.AddItem(yenItem, totalYen);
        }

        if (interactPromptUI != null)
            interactPromptUI.SetActive(false);

        if (statusText != null)
        {
            statusText.gameObject.SetActive(true);
            statusText.text = $"Prodáno! +{totalYen} Yen ({servedCount}/{targetCustomersToServe})";
        }

        UpdateUI();

        if (servedCount >= targetCustomersToServe)
        {
            EndMinigame(true);
        }
    }

    private bool HasEnoughInInventory(ItemData item, int needed)
    {
        int total = 0;
        foreach (var slot in playerInventory.slots)
        {
            if (slot != null && !slot.IsEmpty && slot.item == item)
            {
                total += slot.amount;
                if (total >= needed) return true;
            }
        }
        return false;
    }

    private void RemoveItemFromInventory(ItemData item, int amount)
    {
        int left = amount;
        for (int i = 0; i < playerInventory.slots.Count; i++)
        {
            if (left <= 0) break;
            var slot = playerInventory.slots[i];
            if (slot == null || slot.IsEmpty || slot.item != item) continue;

            int take = Mathf.Min(slot.amount, left);
            playerInventory.RemoveFromSlot(i, take);
            left -= take;
        }
    }

    private void EndMinigame(bool won)
    {
        if (!IsRunning) return;

        IsRunning = false;
        activeCustomerSpot = null;

        if (interactPromptUI != null)
            interactPromptUI.SetActive(false);

        SetCustomersVisibility(false);

        if (endRoutine != null)
            StopCoroutine(endRoutine);

        endRoutine = StartCoroutine(EndMinigameRoutine(won));
    }

    private IEnumerator EndMinigameRoutine(bool won)
    {
        if (minigameHUD != null)
            minigameHUD.SetActive(true);

        if (timerText != null)
            timerText.gameObject.SetActive(false);

        if (progressText != null)
            progressText.gameObject.SetActive(false);

        if (statusText != null)
        {
            statusText.gameObject.SetActive(true);
            statusText.text = won
                ? $"DAL JSI TO! Obslouženo {servedCount}/{targetCustomersToServe} zákazníků."
                : $"NEDAL JSI TO! Čas vypršel. Obslouženo {servedCount}/{targetCustomersToServe}.";
        }

        yield return new WaitForSeconds(Mathf.Max(0.1f, endMessageDuration));

        if (statusText != null)
            statusText.gameObject.SetActive(false);

        if (minigameHUD != null)
            minigameHUD.SetActive(false);

        if (won) onMinigameWon?.Invoke();
        else onMinigameLost?.Invoke();

        endRoutine = null;
    }

    private void UpdateUI()
    {
        if (timerText != null)
        {
            int mins = Mathf.FloorToInt(remainingTime / 60f);
            int secs = Mathf.FloorToInt(remainingTime % 60f);
            timerText.text = $"Čas: {mins:00}:{secs:00}";
        }

        if (progressText != null)
            progressText.text = $"Zákazníci: {servedCount} / {targetCustomersToServe}";
    }
}