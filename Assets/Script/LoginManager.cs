//using UnityEngine;
//using TMPro;
//using UnityEngine.SceneManagement;
//using System.Collections.Generic;
//using Firebase.Firestore;
//using Firebase.Extensions;
//using Unity.Services.Analytics;
//using Unity.Services.Core;
//public class LoginManager : MonoBehaviour
//{
//    // Inspector에서 연결할 UI 컴포넌트
//    public TMP_InputField nicknameInput;
//    public TextMeshProUGUI statusText;
//    private const int MIN_LENGTH = 2; // 닉네임 최소 길이
//    private const int MAX_LENGTH = 9; // 닉네임 최대 길이

//    private FirebaseFirestore db;

//    void Start()
//    {
//        // FirebaseManager 싱글톤에서 Firestore 인스턴스 가져오기
//        if (FirebaseManager.Instance != null)
//        {
//            db = FirebaseManager.Instance.db;
//        }
//        else
//        {
//            Debug.LogError("FirebaseManager 인스턴스를 찾을 수 없습니다. Firebase 초기화 확인이 필요합니다.");
//            // 오류 상태 표시
//            statusText.text = "오류: 서버 연결 문제";
//            return;
//        }

//        // 초기 상태 메시지 설정
//        statusText.text = "환영합니다!";
//        //엔터키 설정
//        nicknameInput.onSubmit.AddListener(OnNicknameSubmit);
//    }

//    // 로그인 버튼 클릭 시 호출될 메인 함수
//    public void AttemptLogin()
//    {
//        // 입력된 닉네임 가져오기 및 공백 제거
//        //string studentId = studentIdInput.text.Trim();
//        // 입력된 닉네임 가져오기 및 공백 제거
//        string nickname = nicknameInput.text.Trim();

//        if (string.IsNullOrEmpty(nickname))
//        {
//            statusText.text = "닉네임을 입력해주세요!";
//            return;
//        }


//        // 닉네임 길이 유효성 검사 (한글, 영어 모두 허용)
//        if (nickname.Length < MIN_LENGTH || nickname.Length > MAX_LENGTH)
//        {
//            statusText.text = $"닉네임은 {MIN_LENGTH}자 이상 {MAX_LENGTH}자 이하로 설정해야 합니다.";
//            return; 
//        }

//        // 학번을 유저 고유 ID로 사용하여 Firestore에 기록합니다.
//        //RegisterUser(studentId);
//        RegisterUser(nickname);
//    }
//    //엔터키 입력 감지
//    private void OnNicknameSubmit(string text)
//    {
//        // Enter 키를 누른 후 바로 로그인 시도
//        AttemptLogin();
//    }

//    private void RegisterUser(string nickname)
//    {
//        statusText.text = "사용자 정보를 서버에 기록 중...";

//        // 1. Firebase Firestore에 사용자 정보 저장 (새 문서 생성 또는 덮어쓰기)
//        // 닉네임을 문서 ID로 사용하여 고유성을 확보합니다.
//        DocumentReference userDocRef = db.Collection("users").Document(nickname);

//        Dictionary<string, object> userData = new Dictionary<string, object>
//        {
//            { "nickname", nickname },
//            { "best_score", 0 }, // 초기 점수 0으로 설정
//            { "last_login", FieldValue.ServerTimestamp } // 로그인/업데이트 시각 기록
//        };

//        // SetOptions.MergeAll을 사용하여 기존 문서가 있어도 덮어쓰지 않고 필드만 업데이트
//        userDocRef.SetAsync(userData, SetOptions.MergeAll).ContinueWithOnMainThread(task =>
//        {
//            if (task.IsFaulted)
//            {
//                // 실패
//                statusText.text = "서버 기록 실패: " + task.Exception.Message;
//                Debug.LogError("Firebase 사용자 기록 실패: " + task.Exception);
//            }
//            else
//            {
//                // 성공
//                Debug.Log($"Firebase에 사용자 '{nickname}' 정보 기록 성공.");

//                // 2. 닉네임을 PlayerPrefs에 저장하여 게임 전체에서 참조 가능하게 함
//                PlayerPrefs.SetString("CurrentStudentId", nickname);
//                PlayerPrefs.Save();

//                // 최종 성공 및 씬 전환
//                statusText.text = $"'{nickname}'님 환영합니다! 게임 시작 중...";
//                SceneManager.LoadScene("Lobby Scene"); // Lobby Scene 씬으로 이동
//            }
//        });
//    }

//}

using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using Firebase.Firestore;
using Firebase.Extensions;
using Unity.Services.Analytics;
using Unity.Services.Core;
using System.Linq;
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

    public string currentAppVersion = "0.1.4"; // 앱버전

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
        Dictionary<string, object> updateData = new Dictionary<string, object>
        {
            { "app_version", version },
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
            { "app_version", version } // 기록 시점의 버전도 함께 기록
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
}