using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Deduces the Blackwood address from the office records (dispatch log,
/// rent ledger, street fragment) and confirms it against the expected id.
/// </summary>
public class BlackwoodAddressPuzzle : MonoBehaviour
{
    [Tooltip("The address id the records point to.")]
    public string expectedAddressId = "27 Camden Road";
    public string[] candidateAddresses = { "14 Marlowe Street", "27 Camden Road", "9 Blackwood Lane" };

    public Text feedback;
    public Texture2D blackwoodAddressTexture;
    public UnityEvent onSolved = new UnityEvent();

    public bool IsSolved { get { return ProgressionState.evelyn_address_found; } }

    /// <summary>Called by one of the candidate address buttons.</summary>
    public void Select(string address)
    {
        if (IsSolved)
            return;
        if (!ProgressionState.secretary_evelyn_revealed)
        {
            if (feedback != null) feedback.text = "I have no name or street to check yet.";
            return;
        }
        if (address != expectedAddressId)
        {
            if (feedback != null) feedback.text = "That address doesn't fit the records.";
            return;
        }

        ProgressionState.evelyn_address_found = true;
        ProgressionState.act4_office_complete = true;
        CaseState.blackwoodHouseUnlocked = true;
        ProgressionState.act4_blackwood_house_unlocked = true;
        ProgressionState.blackwood_map_available = true;
        GameInventory.Add("blackwood_address", "Blackwood Address", blackwoodAddressTexture);
        if (feedback != null) feedback.text = "The records agree: Evelyn & Thomas Blackwood, 27 Camden Road.";
        if (onSolved != null) onSolved.Invoke();
    }
}
