using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Gorge.Net
{
// Кнопки меню: Соло / Хост / Войти + поле кода + текст кода хоста.
// Кнопки принимают только void — async-методы bootstrap'а заворачиваем
// в async void-хендлеры с try/catch (ошибки — в statusText).
// hostCodeText должен лежать ВНЕ menuPanel — код нужен всю сессию,
// а панель скрывается после старта.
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

    // Для автостарта из главного меню: он ведёт сеть сам, а меню сцены
    // прячет тем же путём, что и кнопки (панель вместе с камерой меню).
    public void ShowConnecting(string status) => SetBusy(true, status);

    public void ShowFailure(string status) => SetBusy(false, status);

    public void EnterGameStartedOutside(string hostCode)
    {
        if (hostCode != null && hostCodeText != null) hostCodeText.text = $"Код: {hostCode}";
        EnterGame();
    }

    async void OnHost()
    {
        SetBusy(true, "Создаю комнату…");
        try
        {
            string code = await bootstrap.HostRelay();
            if (hostCodeText != null) hostCodeText.text = $"Код: {code}";
            EnterGame();
        }
        catch (System.Exception e)
        {
            SetBusy(false, $"Ошибка: {e.Message}");
        }
    }

    async void OnJoin()
    {
        string code = joinCodeInput != null ? joinCodeInput.text.Trim().ToUpper() : "";
        if (code.Length == 0) { SetBusy(false, "Введи код комнаты"); return; }
        SetBusy(true, "Подключаюсь…");
        try
        {
            await bootstrap.JoinRelay(code);
            EnterGame();
        }
        catch (System.Exception e)
        {
            SetBusy(false, $"Ошибка: {e.Message}");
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
