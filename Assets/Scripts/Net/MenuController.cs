using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Gorge.Net
{
// Menu buttons: Solo / Host / Join + code field + host code text.
// Buttons accept only void — the bootstrap's async methods are wrapped
// in async void handlers with try/catch (errors go to statusText).
// hostCodeText must live OUTSIDE menuPanel — the code is needed all session,
// while the panel hides after start.
public class MenuController : MonoBehaviour
{
    [SerializeField] NetworkBootstrap bootstrap = null;
    [SerializeField] Button soloButton = null;
    [SerializeField] Button hostButton = null;
    [SerializeField] Button joinButton = null;
    [SerializeField] TMP_InputField joinCodeInput = null;
    [SerializeField] TMP_Text hostCodeText = null;
    [SerializeField] TMP_Text statusText = null;
    [SerializeField] GameObject menuPanel = null;
    [SerializeField] GameObject menuCamera = null;

    void Awake()
    {
        if (bootstrap == null) bootstrap = FindAnyObjectByType<NetworkBootstrap>();
    }

    void Start()
    {
        if (soloButton != null) soloButton.onClick.AddListener(OnSolo);
        if (hostButton != null) hostButton.onClick.AddListener(OnHost);
        if (joinButton != null) joinButton.onClick.AddListener(OnJoin);
    }

    void OnSolo()
    {
        bootstrap.Solo();
        EnterGame();
    }

    // For autostart from the main menu: it drives the network itself and hides
    // the scene menu the same way the buttons do (panel together with menu camera).
    public void ShowConnecting(string status) => SetBusy(true, status);

    public void ShowFailure(string status) => SetBusy(false, status);

    public void EnterGameStartedOutside(string hostCode)
    {
        if (hostCode != null && hostCodeText != null) hostCodeText.text = $"Code: {hostCode}";
        EnterGame();
    }

    async void OnHost()
    {
        SetBusy(true, "Creating room...");
        try
        {
            string code = await bootstrap.HostRelay();
            if (hostCodeText != null) hostCodeText.text = $"Code: {code}";
            EnterGame();
        }
        catch (System.Exception e)
        {
            SetBusy(false, $"Error: {e.Message}");
        }
    }

    async void OnJoin()
    {
        string code = joinCodeInput != null ? joinCodeInput.text.Trim().ToUpper() : "";
        if (code.Length == 0) { SetBusy(false, "Enter the room code"); return; }
        SetBusy(true, "Connecting...");
        try
        {
            await bootstrap.JoinRelay(code);
            EnterGame();
        }
        catch (System.Exception e)
        {
            SetBusy(false, $"Error: {e.Message}");
        }
    }

    void EnterGame()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        if (menuCamera != null) menuCamera.SetActive(false);
        if (statusText != null) statusText.text = "";
        SetButtons(true);
    }

    void SetBusy(bool busy, string status)
    {
        SetButtons(!busy);
        if (statusText != null) statusText.text = status;
    }

    void SetButtons(bool on)
    {
        if (soloButton != null) soloButton.interactable = on;
        if (hostButton != null) hostButton.interactable = on;
        if (joinButton != null) joinButton.interactable = on;
    }
}
}
