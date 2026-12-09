using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject panelLogin;
    [SerializeField] private GameObject panelGame;

    [Header("Login")]
    [SerializeField] private TMP_InputField inputUsername;
    [SerializeField] private TMP_InputField inputPassword;
    [SerializeField] private Button buttonLogin;
    [SerializeField] private TMP_Text textLoginStatus;

    [Header("Game")]
    [SerializeField] private TMP_Text textWelcome;
    [SerializeField] private TMP_InputField inputCharacterName;
    [SerializeField] private TMP_Dropdown dropdownClass;
    [SerializeField] private Button buttonCreate;
    [SerializeField] private TMP_Dropdown dropdownCharacters;
    [SerializeField] private TMP_Text textStats;
    [SerializeField] private Button buttonLevelUp;
    [SerializeField] private TMP_Text textGameStatus;
    [SerializeField] private Button buttonLogout;

    [Header("API")]
    [SerializeField] private ApiClient apiClient;

    private readonly List<ClassDto> classes = new List<ClassDto>();
    private readonly List<CharacterDto> characters = new List<CharacterDto>();
    private bool isBusy;

    private void Awake()
    {
        if (buttonLogin != null) buttonLogin.onClick.AddListener(OnLoginClicked);
        if (buttonCreate != null) buttonCreate.onClick.AddListener(OnCreateClicked);
        if (buttonLevelUp != null) buttonLevelUp.onClick.AddListener(OnLevelUpClicked);
        if (buttonLogout != null) buttonLogout.onClick.AddListener(OnLogoutClicked);
        if (dropdownCharacters != null) dropdownCharacters.onValueChanged.AddListener(OnCharacterChanged);

        if (dropdownClass != null) dropdownClass.ClearOptions();
        if (dropdownCharacters != null) dropdownCharacters.ClearOptions();

        ShowLoginPanel();
        SetLoginStatus(string.Empty);
        SetGameStatus(string.Empty);
    }

    private void OnLoginClicked()
    {
        if (isBusy) return;

        string username = inputUsername != null ? inputUsername.text.Trim() : string.Empty;
        string password = inputPassword != null ? inputPassword.text : string.Empty;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            SetLoginStatus("Vui lòng nhập tên đăng nhập và mật khẩu.");
            return;
        }

        StartCoroutine(LoginCoroutine(username, password));
    }

    private IEnumerator LoginCoroutine(string username, string password)
    {
        isBusy = true;
        SetLoginInteractable(false);
        SetLoginStatus("Đang đăng nhập…");

        LoginRequest body = new LoginRequest { username = username, password = password };
        string json = JsonUtility.ToJson(body);

        yield return apiClient.Post("/api/auth/login", json, (statusCode, responseText, errorMessage) =>
        {
            if (statusCode == 200)
            {
                LoginResponse response = SafeFromJson<LoginResponse>(responseText);
                if (response == null || string.IsNullOrEmpty(response.token))
                {
                    SetLoginStatus("Không đọc được dữ liệu đăng nhập.");
                    return;
                }

                apiClient.SetToken(response.token);
                if (inputPassword != null) inputPassword.text = string.Empty;
                SetLoginStatus(string.Empty);
                ShowGamePanel();
                StartCoroutine(LoadGameDataCoroutine());
                return;
            }

            if (statusCode == 401)
            {
                SetLoginStatus("Sai tên đăng nhập hoặc mật khẩu");
                return;
            }

            SetLoginStatus(string.IsNullOrEmpty(errorMessage) ? "Đăng nhập thất bại." : errorMessage);
        });

        SetLoginInteractable(true);
        isBusy = false;
    }

    private IEnumerator LoadGameDataCoroutine()
    {
        isBusy = true;
        SetGameInteractable(false);
        SetGameStatus("Đang tải dữ liệu...");

        bool failed = false;

        yield return apiClient.Get("/api/accounts/me", (statusCode, responseText, errorMessage) =>
        {
            if (HandleUnauthorized(statusCode)) { failed = true; return; }
            if (statusCode != 200)
            {
                SetGameStatus(string.IsNullOrEmpty(errorMessage) ? "Không tải được tài khoản." : errorMessage);
                failed = true;
                return;
            }

            AccountDto account = SafeFromJson<AccountDto>(responseText);
            if (account == null)
            {
                SetGameStatus("Không đọc được dữ liệu tài khoản.");
                failed = true;
                return;
            }

            if (textWelcome != null)
            {
                textWelcome.text = "Xin chào " + account.username + " · Số dư: " + account.balance + " Xu";
            }
        });

        if (failed)
        {
            SetGameInteractable(true);
            isBusy = false;
            yield break;
        }

        yield return apiClient.Get("/api/classes", (statusCode, responseText, errorMessage) =>
        {
            if (HandleUnauthorized(statusCode)) { failed = true; return; }
            if (statusCode != 200)
            {
                SetGameStatus(string.IsNullOrEmpty(errorMessage) ? "Không tải được danh sách lớp." : errorMessage);
                failed = true;
                return;
            }

            ClassList list = ParseClassList(responseText);
            classes.Clear();
            if (list != null && list.items != null)
            {
                classes.AddRange(list.items);
            }
            RefreshClassDropdown();
        });

        if (failed)
        {
            SetGameInteractable(true);
            isBusy = false;
            yield break;
        }

        yield return apiClient.Get("/api/characters", (statusCode, responseText, errorMessage) =>
        {
            if (HandleUnauthorized(statusCode)) { failed = true; return; }
            if (statusCode != 200)
            {
                SetGameStatus(string.IsNullOrEmpty(errorMessage) ? "Không tải được danh sách nhân vật." : errorMessage);
                failed = true;
                return;
            }

            CharacterList list = ParseCharacterList(responseText);
            characters.Clear();
            if (list != null && list.items != null)
            {
                characters.AddRange(list.items);
            }
            RefreshCharacterDropdown();
            SetGameStatus(string.Empty);
        });

        SetGameInteractable(true);
        isBusy = false;
    }

    private void OnCreateClicked()
    {
        if (isBusy) return;

        string characterName = inputCharacterName != null ? inputCharacterName.text.Trim() : string.Empty;
        if (characterName.Length < 2 || characterName.Length > 50)
        {
            SetGameStatus("Tên nhân vật phải từ 2 đến 50 ký tự.");
            return;
        }

        if (classes.Count == 0 || dropdownClass == null)
        {
            SetGameStatus("Chưa có dữ liệu lớp nhân vật.");
            return;
        }

        int classIndex = dropdownClass.value;
        if (classIndex < 0 || classIndex >= classes.Count)
        {
            SetGameStatus("Vui lòng chọn lớp nhân vật hợp lệ.");
            return;
        }

        StartCoroutine(CreateCharacterCoroutine(characterName, classes[classIndex].id));
    }

    private IEnumerator CreateCharacterCoroutine(string characterName, int classId)
    {
        isBusy = true;
        SetGameInteractable(false);
        SetGameStatus("Đang tạo nhân vật...");

        CreateCharacterRequest body = new CreateCharacterRequest { name = characterName, classId = classId };
        string json = JsonUtility.ToJson(body);

        yield return apiClient.Post("/api/characters", json, (statusCode, responseText, errorMessage) =>
        {
            if (HandleUnauthorized(statusCode)) return;

            if (statusCode == 201)
            {
                CharacterDto created = SafeFromJson<CharacterDto>(responseText);
                if (created == null)
                {
                    SetGameStatus("Không đọc được dữ liệu nhân vật mới.");
                    return;
                }

                characters.Add(created);
                RefreshCharacterDropdown(created.id);
                if (inputCharacterName != null) inputCharacterName.text = string.Empty;
                SetGameStatus("Tạo nhân vật thành công.");
                return;
            }

            SetGameStatus(string.IsNullOrEmpty(errorMessage) ? "Tạo nhân vật thất bại." : errorMessage);
        });

        SetGameInteractable(true);
        isBusy = false;
    }

    private void OnLevelUpClicked()
    {
        if (isBusy) return;

        CharacterDto selected = GetSelectedCharacter();
        if (selected == null)
        {
            SetGameStatus("Chưa có nhân vật để thăng cấp.");
            UpdateLevelUpButtonState();
            return;
        }

        StartCoroutine(LevelUpCoroutine(selected.id));
    }

    private IEnumerator LevelUpCoroutine(int characterId)
    {
        isBusy = true;
        SetGameInteractable(false);
        SetGameStatus("Đang thăng cấp...");

        yield return apiClient.Post("/api/characters/" + characterId + "/level-up", "{}", (statusCode, responseText, errorMessage) =>
        {
            if (HandleUnauthorized(statusCode)) return;

            if (statusCode == 200)
            {
                CharacterDto updated = SafeFromJson<CharacterDto>(responseText);
                if (updated == null)
                {
                    SetGameStatus("Không đọc được dữ liệu thăng cấp.");
                    return;
                }

                int index = characters.FindIndex(c => c.id == updated.id);
                if (index >= 0) characters[index] = updated;
                RefreshCharacterDropdown(updated.id);
                SetGameStatus("Thăng cấp thành công.");
                return;
            }

            if (statusCode == 409)
            {
                SetGameStatus(string.IsNullOrEmpty(errorMessage) ? "Nhân vật đã đạt cấp tối đa." : errorMessage);
                UpdateLevelUpButtonState();
                return;
            }

            if (statusCode == 404)
            {
                SetGameStatus(string.IsNullOrEmpty(errorMessage) ? "Không tìm thấy nhân vật." : errorMessage);
                StartCoroutine(ReloadCharactersCoroutine());
                return;
            }

            SetGameStatus(string.IsNullOrEmpty(errorMessage) ? "Thăng cấp thất bại." : errorMessage);
        });

        SetGameInteractable(true);
        isBusy = false;
    }

    private IEnumerator ReloadCharactersCoroutine()
    {
        yield return apiClient.Get("/api/characters", (statusCode, responseText, errorMessage) =>
        {
            if (HandleUnauthorized(statusCode)) return;
            if (statusCode != 200)
            {
                SetGameStatus(string.IsNullOrEmpty(errorMessage) ? "Không tải lại được danh sách nhân vật." : errorMessage);
                return;
            }

            CharacterList list = ParseCharacterList(responseText);
            characters.Clear();
            if (list != null && list.items != null)
            {
                characters.AddRange(list.items);
            }
            RefreshCharacterDropdown();
        });
    }

    private void OnCharacterChanged(int index)
    {
        UpdateCharacterStats();
    }

    private void OnLogoutClicked()
    {
        ClearSessionAndShowLogin(string.Empty);
    }

    private void RefreshClassDropdown()
    {
        if (dropdownClass == null) return;

        dropdownClass.ClearOptions();
        List<string> options = new List<string>();
        for (int i = 0; i < classes.Count; i++)
        {
            options.Add(classes[i].name);
        }
        dropdownClass.AddOptions(options);
        dropdownClass.value = 0;
        dropdownClass.RefreshShownValue();
    }

    private void RefreshCharacterDropdown(int selectedCharacterId)
    {
        if (dropdownCharacters == null) return;

        dropdownCharacters.ClearOptions();
        List<string> options = new List<string>();
        int selectedIndex = 0;

        for (int i = 0; i < characters.Count; i++)
        {
            CharacterDto c = characters[i];
            options.Add(c.name + " – " + c.className + " (Lv " + c.level + ")");
            if (c.id == selectedCharacterId)
            {
                selectedIndex = i;
            }
        }

        dropdownCharacters.AddOptions(options);

        if (characters.Count > 0)
        {
            dropdownCharacters.value = Mathf.Clamp(selectedIndex, 0, characters.Count - 1);
            dropdownCharacters.RefreshShownValue();
        }

        UpdateCharacterStats();
    }

    private void RefreshCharacterDropdown()
    {
        int selectedId = -1;
        CharacterDto selected = GetSelectedCharacter();
        if (selected != null) selectedId = selected.id;
        RefreshCharacterDropdown(selectedId);
    }

    private void UpdateCharacterStats()
    {
        CharacterDto selected = GetSelectedCharacter();
        if (selected == null)
        {
            if (textStats != null) textStats.text = "Chưa có nhân vật – hãy tạo ở khung bên trái";
            UpdateLevelUpButtonState();
            return;
        }

        if (textStats != null)
        {
            textStats.text = "Tên: " + selected.name +
                             "\nLớp: " + selected.className +
                             "\nCấp: " + selected.level +
                             "\nHP: " + selected.hp +
                             "\nCông: " + selected.attack +
                             "\nThủ: " + selected.defense;
        }

        UpdateLevelUpButtonState();
    }

    private CharacterDto GetSelectedCharacter()
    {
        if (dropdownCharacters == null) return null;
        int index = dropdownCharacters.value;
        if (index < 0 || index >= characters.Count) return null;
        return characters[index];
    }

    private void UpdateLevelUpButtonState()
    {
        if (buttonLevelUp == null) return;
        CharacterDto selected = GetSelectedCharacter();
        buttonLevelUp.interactable = !isBusy && selected != null && selected.level < 100;
    }

    private bool HandleUnauthorized(long statusCode)
    {
        if (statusCode != 401) return false;
        ClearSessionAndShowLogin("Phiên đăng nhập hết hạn, hãy đăng nhập lại.");
        return true;
    }

    private void ClearSessionAndShowLogin(string loginMessage)
    {
        isBusy = false;
        if (apiClient != null) apiClient.ClearToken();
        classes.Clear();
        characters.Clear();

        if (dropdownClass != null) dropdownClass.ClearOptions();
        if (dropdownCharacters != null) dropdownCharacters.ClearOptions();
        if (inputPassword != null) inputPassword.text = string.Empty;
        if (inputCharacterName != null) inputCharacterName.text = string.Empty;
        if (textWelcome != null) textWelcome.text = string.Empty;
        if (textStats != null) textStats.text = "Chưa có nhân vật – hãy tạo ở khung bên trái";
        if (textGameStatus != null) textGameStatus.text = string.Empty;

        ShowLoginPanel();
        SetLoginStatus(loginMessage);
        SetLoginInteractable(true);
        SetGameInteractable(true);
        UpdateLevelUpButtonState();
    }

    private void ShowLoginPanel()
    {
        if (panelLogin != null) panelLogin.SetActive(true);
        if (panelGame != null) panelGame.SetActive(false);
    }

    private void ShowGamePanel()
    {
        if (panelLogin != null) panelLogin.SetActive(false);
        if (panelGame != null) panelGame.SetActive(true);
    }

    private void SetLoginStatus(string message)
    {
        if (textLoginStatus != null) textLoginStatus.text = message ?? string.Empty;
    }

    private void SetGameStatus(string message)
    {
        if (textGameStatus != null) textGameStatus.text = message ?? string.Empty;
    }

    private void SetLoginInteractable(bool interactable)
    {
        if (buttonLogin != null) buttonLogin.interactable = interactable;
    }

    private void SetGameInteractable(bool interactable)
    {
        if (buttonCreate != null) buttonCreate.interactable = interactable;
        if (buttonLogout != null) buttonLogout.interactable = interactable;
        if (inputCharacterName != null) inputCharacterName.interactable = interactable;
        if (dropdownClass != null) dropdownClass.interactable = interactable;
        if (dropdownCharacters != null) dropdownCharacters.interactable = interactable;
        if (buttonLevelUp != null)
        {
            CharacterDto selected = GetSelectedCharacter();
            buttonLevelUp.interactable = interactable && selected != null && selected.level < 100;
        }
    }

    private ClassList ParseClassList(string json)
    {
        return SafeFromJson<ClassList>(WrapArrayJson(json));
    }

    private CharacterList ParseCharacterList(string json)
    {
        return SafeFromJson<CharacterList>(WrapArrayJson(json));
    }

    private string WrapArrayJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return json;
        string trimmed = json.Trim();
        if (trimmed.StartsWith("[", StringComparison.Ordinal))
        {
            return "{\"items\":" + trimmed + "}";
        }
        return trimmed;
    }

    private T SafeFromJson<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            return JsonUtility.FromJson<T>(json);
        }
        catch
        {
            return null;
        }
    }
}
