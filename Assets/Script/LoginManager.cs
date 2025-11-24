using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using Firebase.Firestore;
using Firebase.Extensions;
using Unity.Services.Analytics;
using Unity.Services.Core;
using System.Linq;
using System;
public class LoginManager : MonoBehaviour
{
    public TextMeshProUGUI statusText;
    //  ID
    public GameObject LoginPanel;
    public TMP_InputField idInput;

    // 비밀번호
    public GameObject PwPanel;
    public TMP_InputField passwordInput;
    public TextMeshProUGUI pwHeaderTitle; // 비밀번호 패널 제목 (로그인/회원가입 안내)

    // 닉네임
    public GameObject NicknamePanel;
    public TMP_InputField nicknameSettingInput;

    private const int MIN_ID_LENGTH = 2;
    private const int MAX_ID_LENGTH = 9;
    private const int MIN_PW_LENGTH = 4; // 비밀번호 최소 길이

    private FirebaseFirestore db;

    private string currentID;
    private string currentPW;
    private bool isNewUser;

    public string currentAppVersion = "0.1.4"; // 현재 앱버전
    public string requiredAppVersion = "0.0.0"; // Firestore에서 불러올 버전
    public string PcdownloadURL = "https://drive.google.com/file/d/17CLsBUn4eLqBeycmUOLnkJEoqf0DLNhi/view?usp=sharing";
    public string AnddownloadURL = "https://drive.google.com/file/d/17CLsBUn4eLqBeycmUOLnkJEoqf0DLNhi/view?usp=sharing";
    //public string IosdownloadURL = "ios빌드 아직 구현x";
    void Start()
    {
        // Firebase 초기화 
        if (FirebaseManager.Instance != null)
        {
            db = FirebaseManager.Instance.db;
        }
        else
        {
            Debug.LogError("FirebaseManager 인스턴스를 찾을 수 없습니다. Firebase 초기화 확인이 필요합니다.");
            statusText.text = "오류: 서버 연결 문제";
            return;
        }
        SetPanelActive(false, false, false); // 모든 패널 비활성화
        statusText.text = "앱 버전 확인 중...";
        CheckAppVersion(); // 버전 체크 시작 함수

        // ID 입력 패널만 먼저 활성화 할게요
        SetPanelActive(true, false, false);
        statusText.text = "ID를 입력해주세요!";

        idInput.onSubmit.AddListener(OnIdSubmit);
        passwordInput.onSubmit.AddListener(OnPasswordSubmit);
        nicknameSettingInput.onSubmit.AddListener(OnNicknameSubmit);
    }

    private void SetPanelActive(bool login, bool pw, bool nick)
    {
        LoginPanel.SetActive(login);
        PwPanel.SetActive(pw);
        NicknamePanel.SetActive(nick);
    }
    private void CheckAppVersion()
    {
        DocumentReference versionDocRef = db.Collection("appversion").Document("appversion");

        versionDocRef.GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError($"버전 정보 불러오기 실패: {task.Exception}");
                statusText.text = "서버 연결 오류. 로그인 시도 중...";
                ContinueLoginProcess();
                return;
            }

            DocumentSnapshot snapshot = task.Result;
            bool versionCheckPassed = false; // 버전 체크 통과 여부 플래그

            if (snapshot.Exists)
            {
                // TryGetValue를 사용하여 필드 존재 확인 및 값을 string으로 추출
                if (snapshot.TryGetValue("appversion", out object versionObj))
                {
                    // object를 string으로 안전하게 변환
                    requiredAppVersion = versionObj as string;

                    if (!string.IsNullOrEmpty(requiredAppVersion))
                    {
                        try
                        {
                            // System.Version 객체를 사용하여 버전 비교
                            Version current = new Version(currentAppVersion);
                            Version required = new Version(requiredAppVersion);

                            // required > current 일 경우 (새 버전이 존재할 경우)
                            if (required.CompareTo(current) > 0)
                            {
                                Debug.Log($"[강제 업데이트] 현재: {currentAppVersion}, 요구: {requiredAppVersion}");
                                ForceUpdate();
                                return; // 업데이트 필요 시 여기서 함수 종료
                            }
                            versionCheckPassed = true; //버전 체크 통과
                        }
                        catch (Exception e)
                        {
                            Debug.LogError($"버전 문자열 파싱 오류: {e.Message}. 포맷을 '1.0.0' 형식으로 확인하세요.");
                            statusText.text = "버전 데이터 오류. 로그인 시도 중...";
                        }
                    }
                }

                if (!versionCheckPassed)
                {
                    // 문서에는 있지만 필드가 없거나 값 추출에 실패한 경우
                    Debug.LogWarning("Firestore에 필수 'appversion' 필드 값이 없거나 유효하지 않습니다.");
                }
            }
            else
            {
                Debug.LogWarning("Firestore에 'appversion' 문서가 존재하지 않습니다.");
            }

            // 버전 체크를 통과했거나 (versionCheckPassed = true)
            // 버전 체크 중 오류가 발생하여 로그인 프로세스 진행을 선택한 경우
            ContinueLoginProcess();
        });
    }
    private void ForceUpdate()
    {
        string platform = GetDevicePlatform();
        string targertURL = "";
        if (platform == "PC")
        {
            targertURL = PcdownloadURL;
        }
        else if (platform == "Android")
        {
            targertURL = AnddownloadURL;
        }
        //else if (platform == "ios")
        //{
        //    targertURL = iosdownloadURL;
        //}
        else
        {
            targertURL = PcdownloadURL;
        }

        statusText.text = $"**업데이트 필요** (현재: {currentAppVersion} / 최신: {requiredAppVersion}) 🚨\n다운로드 페이지를 엽니다.";
        Application.OpenURL(targertURL);
        // 업데이트 페이지를 열어준 후, 게임을 종료하여 강제합니다.
        Invoke("QuitApplication", 3f); // 3초 후 종료 (필요한 경우 활성화)
    }
    private void ContinueLoginProcess()
    {
        // 버전 체크가 통과되면 로그인 패널을 활성화하고 ID 입력을 받습니다.
        SetPanelActive(true, false, false);
        statusText.text = "환영합니다! ID를 입력해주세요!";
        idInput.ActivateInputField();
    }
    //ID 입력 및 확인
    public void OnIdSubmit(string text) => CheckIDAndProceed();
    public void CheckIDAndProceed()
    {
        string id = idInput.text.Trim();

        if (string.IsNullOrEmpty(id))
        {
            statusText.text = "환영합니다!";
            return;
        }

        if (id.Length < MIN_ID_LENGTH || id.Length > MAX_ID_LENGTH)
        {
            statusText.text = $"ID는 {MIN_ID_LENGTH}자 이상 {MAX_ID_LENGTH}자 이하로 설정해야 합니다.";
            return;
        }

        currentID = id;
        statusText.text = $"ID '{currentID}' 확인 중...";

        DocumentReference userDocRef = db.Collection("alphatestusers").Document(currentID);

        userDocRef.GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                statusText.text = "서버 연결 오류.";
                Debug.LogError($"ID 확인 실패: {task.Exception}");
                return;
            }

            DocumentSnapshot snapshot = task.Result;

            if (snapshot.Exists)
            {
                // 기존 사용자 (로그인)
                isNewUser = false;
                TransitionToPwPanel(false);
            }
            else
            {
                // 신규 사용자 (회원가입)
                isNewUser = true;
                TransitionToPwPanel(true);
            }
        });
    }

    // 비밀번호 입력 패널로 전환
    private void TransitionToPwPanel(bool isRegister)
    {
        SetPanelActive(false, true, false);

        passwordInput.text = ""; // 비밀번호 필드 초기화

        if (isRegister)
        {
            pwHeaderTitle.text = $"비밀번호({MIN_PW_LENGTH}자 이상)를 설정해주세요.";
            statusText.text = $"회원가입: ID : {currentID}";
        }
        else
        {
            pwHeaderTitle.text = $"비밀번호를 입력해주세요.";
            statusText.text = $"로그인 : ID : {currentID}";
        }
        passwordInput.ActivateInputField();
    }

    // 비밀번호 입력

    public void OnPasswordSubmit(string text) => ProcessPasswordInput();
    public void ProcessPasswordInput()
    {
        currentPW = passwordInput.text;

        if (currentPW.Length < MIN_PW_LENGTH)
        {
            statusText.text = $"비밀번호는 {MIN_PW_LENGTH}자 이상이어야 합니다.";
            return;
        }

        if (isNewUser)
        {
            // 신규 사용자: 비밀번호 설정 완료 -> 닉네임 설정 단계로 이동
            TransitionToNicknamePanel();
        }
        else
        {
            // 기존 사용자:로그인
            VerifyPasswordAndLogin(currentID, currentPW);
        }
    }

    // 닉네임 설정 패널로 전환
    private void TransitionToNicknamePanel()
    {
        SetPanelActive(false, false, true);

        nicknameSettingInput.text = "";
        statusText.text = $"비밀번호가 설정되었습니다! 닉네임을 정해주세요! (2~9자)";

        nicknameSettingInput.ActivateInputField();
    }

    // 기존 사용자: 비밀번호 검증
    private void VerifyPasswordAndLogin(string id, string password)
    {
        statusText.text = "비밀번호 확인 중...";
        DocumentReference userDocRef = db.Collection("alphatestusers").Document(id);

        userDocRef.GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || !task.Result.Exists)
            {
                statusText.text = "로그인 오류: 사용자 정보를 찾을 수 없습니다.";
                return;
            }

            string storedPassword = task.Result.GetValue<string>("password");

            if (storedPassword == password) // 평문 비교
            {
                string nickname = task.Result.GetValue<string>("nickname");
                FinalizeLogin(id, nickname);
            }
            else
            {
                statusText.text = "비밀번호가 일치하지 않습니다.";
                passwordInput.text = "";
                passwordInput.ActivateInputField();
            }
        });
    }

    // 닉네임 설정

    public void OnNicknameSubmit(string text) => FinalizeRegistration();

    public void FinalizeRegistration()
    {
        if (!isNewUser) return;

        string nickname = nicknameSettingInput.text.Trim();

        if (string.IsNullOrEmpty(nickname))
        {
            statusText.text = "닉네임을 입력해주세요!";
            return;
        }

        if (nickname.Length < MIN_ID_LENGTH || nickname.Length > MAX_ID_LENGTH)
        {
            statusText.text = $"닉네임은 {MIN_ID_LENGTH}자 이상 {MAX_ID_LENGTH}자 이하로 설정해야 합니다.";
            return;
        }
        CheckNicknameDuplicate(nickname);
    }
    private void CheckNicknameDuplicate(string nickname)
    {
        statusText.text = $"닉네임 '{nickname}' 중복 확인 중...";

        // alphatestusers 컬렉션 전체에서 'nickname' 필드가 입력값과 일치하는 문서를 찾습니다.
        db.Collection("alphatestusers")
            .WhereEqualTo("nickname", nickname) // 'nickname' 필드가 입력된 닉네임과 같은지 쿼리
            .Limit(1) // 하나만 찾아도 충분하므로 Limit(1)로 효율 증가
            .GetSnapshotAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                {
                    statusText.text = "서버 연결 오류.";
                    Debug.LogError($"닉네임 중복 확인 실패: {task.Exception}");
                    return;
                }

                if (task.Result.Count > 0)
                {
                    // 중복된 닉네임이 존재
                    statusText.text = $"닉네임 '{nickname}'은 이미 사용 중입니다. 다른 닉네임을 설정해주세요.";
                    nicknameSettingInput.text = "";
                    nicknameSettingInput.ActivateInputField();
                }
                else
                {
                    // 중복된 닉네임 없음: 최종 등록 진행
                    PerformRegistration(nickname);
                }
            });
    }
    private void PerformRegistration(string nickname)
    {
        statusText.text = "회원가입 정보 저장 중...";

        DocumentReference userDocRef = db.Collection("alphatestusers").Document(currentID);

        Dictionary<string, object> userData = new Dictionary<string, object>
        {
            { "id", currentID },
            { "password", currentPW }, // (보안 경고: 평문 저장)
            { "nickname", nickname },
            { "best_score", 0 },
            { "title", "신입 거북이" },
            { "currentProfileName", "기본프로필" },
            { "last_login", FieldValue.ServerTimestamp }
            

        };

        userDocRef.SetAsync(userData).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                statusText.text = "회원가입 실패: " + task.Exception.Message;
                Debug.LogError("Firebase 회원가입 실패: " + task.Exception);
            }
            else
            {
                Debug.Log($"Firebase에 신규 사용자 '{currentID}' 정보 기록 성공.");
                FinalizeLogin(currentID, nickname);
            }
        });
    }
    // 최종 로그인 처리 및 씬 전환
    private void FinalizeLogin(string id, string nickname)
    {
        PlayerPrefs.SetString("CurrentID", id);
        PlayerPrefs.SetString("CurrentNickname", nickname);
        PlayerPrefs.Save();

        // 파이어베이스에  버전 기록
        RecordLoginHistory(id, currentAppVersion);

        statusText.text = $"'{nickname}'님 환영합니다! 게임 시작 중...";
        SceneManager.LoadScene("Lobby Scene");
    }

    private void RecordLoginHistory(string id, string version)
    {
        DocumentReference userDocRef = db.Collection("alphatestusers").Document(id);

        // 사용자의 최신 버전과 마지막 접속 시각을 바로 확인할 수 있게 해놨어요
        Dictionary<string, object> updateData = new Dictionary<string, object>        {
            { "app_version", version },
            { "platform", GetDevicePlatform() },
            { "last_login", FieldValue.ServerTimestamp }
        };

        userDocRef.SetAsync(updateData, SetOptions.MergeAll).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError($"사용자 문서 업데이트 실패 ({id}): " + task.Exception);
            }
        });

        // 일일 로그인 횟수 저장
        CollectionReference loginHistoryRef = userDocRef.Collection("login_history");

        Dictionary<string, object> loginRecord = new Dictionary<string, object>
        {
            { "timestamp", FieldValue.ServerTimestamp },
            { "app_version", version },
            { "platform", GetDevicePlatform() }
        };

        // 자동 생성된 문서 ID로 새 기록 추가
        loginHistoryRef.AddAsync(loginRecord).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError($"로그인 기록 추가 실패 ({id}): " + task.Exception);
            }
            else
            {
                Debug.Log($"로그인 기록 성공: {id} - {version}");
            }
        });
    }
    // 플랫폼 구분
    private string GetDevicePlatform()
    {
        switch (Application.platform)
        {
            case RuntimePlatform.Android:
                return "Android";
            case RuntimePlatform.IPhonePlayer:
                return "ios";
            case RuntimePlatform.WindowsPlayer:
            //case RuntimePlatform.OSXPlayer:
            //case RuntimePlatform.LinuxPlayer:
                return "PC";
            default:
                return "Other";
        }
    }
}